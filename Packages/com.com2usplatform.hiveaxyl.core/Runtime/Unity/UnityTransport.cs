// Copyright (c) Com2uS Platform Corp. All rights reserved.

#if UNITY_2022_3_OR_NEWER

#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Hive.Axyl.Core.Unity
{
    /// <summary>
    /// Unity implementation of <see cref="ITransport"/> that wraps <see cref="UnityWebRequest"/>.
    /// <para>
    /// <see cref="UnityWebRequest.SendWebRequest"/> must be called on the main thread.
    /// This class uses <see cref="IDispatcher"/> to marshal the call when necessary.
    /// </para>
    /// </summary>
    public sealed class UnityTransport : ITransport
    {
        private readonly IDispatcher m_dispatcher;
        private readonly ILogger? m_logger;

        /// <summary>
        /// Creates a new <see cref="UnityTransport"/>.
        /// </summary>
        /// <param name="dispatcher">Main-thread dispatcher for UnityWebRequest calls.</param>
        /// <param name="logger">Optional logger for diagnostic messages.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="dispatcher"/> is null.</exception>
        public UnityTransport(IDispatcher dispatcher, ILogger? logger = null)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            m_dispatcher = dispatcher;
            m_logger = logger;
        }

        /// <inheritdoc/>
        /// <remarks>
        /// Marshals the request to the main thread via <see cref="IDispatcher"/> because
        /// <see cref="UnityWebRequest.SendWebRequest"/> requires it. Cancellation triggers
        /// <see cref="UnityWebRequest.Abort"/>; the cancelled state is detected by checking
        /// <see cref="CancellationToken.IsCancellationRequested"/> before inspecting
        /// <c>webRequest.result</c> to avoid confusing an aborted request with a network error.
        /// <para>
        /// The per-attempt timeout (<see cref="RequestOptions.Timeout"/>) is measured here,
        /// not by <c>UnityWebRequest.timeout</c>, which only takes whole seconds. When it passes,
        /// the request is aborted and fails with <see cref="HiveErrorCode.DeadlineExceeded"/> and
        /// external code <c>Net_Timeout</c>. A caller's cancellation in the same frame wins and
        /// stays <see cref="HiveErrorCode.Cancelled"/>. If shutdown disposes the dispatcher before
        /// the timeout passes, the attempt is aborted and ends as <see cref="HiveErrorCode.Cancelled"/>,
        /// like a retry wait pending at shutdown.
        /// </para>
        /// </remarks>
        public async Task<Result<HttpResponse>> SendAsync(
            HttpRequest request,
            CancellationToken ct = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            var tcs = new TaskCompletionSource<Result<HttpResponse>>();

            // Marshal to main thread — UnityWebRequest.SendWebRequest() requires it.
            m_dispatcher.Post(() => SendOnMainThread(request, ct, tcs));

#if UNITY_WEBGL
            // Resume on the caller's context: WebGL never services the ThreadPool a
            // ConfigureAwait(false) continuation would be queued to.
            return await tcs.Task;
#else
            return await tcs.Task.ConfigureAwait(false);
#endif
        }

        private async void SendOnMainThread(
            HttpRequest request,
            CancellationToken ct,
            TaskCompletionSource<Result<HttpResponse>> tcs)
        {
            try
            {
                // Early exit for already-cancelled tokens — avoids creating a
                // UnityWebRequest only to Abort() it immediately via ct.Register.
                if (ct.IsCancellationRequested)
                {
                    tcs.TrySetResult(Result<HttpResponse>.Fail(
                        new HiveError(HiveErrorCode.Cancelled, CancellationMessage.k_Request)));
                    return;
                }

                using var webRequest = CreateUnityWebRequest(request);
                using var ctReg = ct.Register(() => webRequest.Abort());

                var operation = webRequest.SendWebRequest();
                var waitEnd = await WaitForOperation(operation, request.Options?.Timeout);

                // Check cancellation FIRST — Abort() puts request in NetworkError state
                // with error string "Request aborted". Checking CT directly is reliable.
                if (ct.IsCancellationRequested)
                {
                    tcs.TrySetResult(Result<HttpResponse>.Fail(
                        new HiveError(HiveErrorCode.Cancelled, CancellationMessage.k_Request)));
                    return;
                }

                if (waitEnd == WaitEnd.DispatcherDisposed)
                {
                    // No frame will check the timeout any more. End the attempt now, as
                    // DispatcherDelay ends a retry wait, instead of waiting on a reply
                    // that may never come.
                    webRequest.Abort();
                    tcs.TrySetResult(Result<HttpResponse>.Fail(
                        new HiveError(HiveErrorCode.Cancelled, CancellationMessage.k_Request)));
                    return;
                }

                if (waitEnd == WaitEnd.TimedOut)
                {
                    webRequest.Abort();
                    var timeoutError = ClassifyNetworkError(
                        isConnectionError: false, isTimedOut: true, errorMessage: null);
                    m_logger?.Log(LogLevel.Error, nameof(UnityTransport),
                        $"Transport error: {timeoutError.Message}");
                    tcs.TrySetResult(Result<HttpResponse>.Fail(timeoutError));
                    return;
                }

                // Unity reports a blocked redirect as ConnectionError while retaining
                // its HTTP status. Keep that response out of network-error retries.
                // WebGL may expose no status at all; it stays a transport failure.
                bool hasRedirectResponse = webRequest.responseCode >= 300
                    && webRequest.responseCode < 400
                    && webRequest.responseCode != 304;

                switch (webRequest.result)
                {
                    case UnityWebRequest.Result.Success:
                    case UnityWebRequest.Result.ProtocolError:
                    case UnityWebRequest.Result.ConnectionError when hasRedirectResponse:
                    case UnityWebRequest.Result.DataProcessingError when hasRedirectResponse:
                        // HTTP-level response received (including blocked redirects) — Result.Ok.
                        // Transport carries bytes; status code interpretation is the caller's job.
                        var headers = ExtractHeaders(webRequest);
                        var body = webRequest.downloadHandler?.data ?? Array.Empty<byte>();
                        var response = new HttpResponse(
                            (int)webRequest.responseCode,
                            headers,
                            body,
                            request);
                        tcs.TrySetResult(Result<HttpResponse>.Ok(response));
                        return;

                    case UnityWebRequest.Result.ConnectionError:
                    case UnityWebRequest.Result.DataProcessingError:
                        var networkError = ClassifyNetworkError(
                            webRequest.result == UnityWebRequest.Result.ConnectionError,
                            isTimedOut: false,
                            webRequest.error);
                        m_logger?.Log(LogLevel.Error, nameof(UnityTransport),
                            $"Transport error: {networkError.Message}");
                        tcs.TrySetResult(Result<HttpResponse>.Fail(networkError));
                        return;

                    default:
                        tcs.TrySetResult(Result<HttpResponse>.Fail(
                            new HiveError(HiveErrorCode.Internal,
                                $"Unexpected request state: {webRequest.result}")));
                        return;
                }
            }
            catch (Exception ex)
            {
                m_logger?.Log(LogLevel.Error, nameof(UnityTransport),
                    $"Unexpected error: {ex.Message}");
                tcs.TrySetResult(Result<HttpResponse>.Fail(
                    new HiveError(HiveErrorCode.Internal, "Internal transport error.")));
            }
        }

        /// <summary>
        /// Adds the device's reachability to the failure signals and delegates
        /// classification to <see cref="NetworkErrorClassifier"/>.
        /// </summary>
        private static HiveError ClassifyNetworkError(bool isConnectionError, bool isTimedOut, string? errorMessage)
        {
            bool isReachable = Application.internetReachability != NetworkReachability.NotReachable;
            return NetworkErrorClassifier.Classify(isConnectionError, isTimedOut, isReachable, errorMessage);
        }

        private static UnityWebRequest CreateUnityWebRequest(HttpRequest request)
        {
            var method = request.Method switch
            {
                HiveHttpMethod.Get => UnityWebRequest.kHttpVerbGET,
                HiveHttpMethod.Post => UnityWebRequest.kHttpVerbPOST,
                HiveHttpMethod.Put => UnityWebRequest.kHttpVerbPUT,
                HiveHttpMethod.Delete => UnityWebRequest.kHttpVerbDELETE,
                HiveHttpMethod.Patch => "PATCH",
                _ => request.Method.ToString().ToUpperInvariant(),
            };

            var webRequest = new UnityWebRequest(request.Url, method);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.redirectLimit = 0;

            if (request.Body != null && request.Body.Length > 0)
            {
                webRequest.uploadHandler = new UploadHandlerRaw(request.Body);
            }

            foreach (var header in request.Headers)
            {
                webRequest.SetRequestHeader(header.Key, header.Value);
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            // The browser's fetch serves stored responses from its HTTP cache, which
            // no native client (the Editor included) does. max-age=0 makes it check
            // them with the server first. Set after the request headers so it always applies.
            webRequest.SetRequestHeader("Cache-Control", "max-age=0");
#endif

            return webRequest;
        }

        private static IReadOnlyDictionary<string, string> ExtractHeaders(UnityWebRequest webRequest)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var responseHeaders = webRequest.GetResponseHeaders();
            if (responseHeaders != null)
            {
                foreach (var kvp in responseHeaders)
                {
                    headers[kvp.Key] = kvp.Value;
                }
            }

            return headers;
        }

        private enum WaitEnd
        {
            Completed,
            TimedOut,
            DispatcherDisposed,
        }

        // The timeout is waited out in slices, so a finished request stops costing a per-frame
        // tick after at most one slice and a disposed dispatcher is noticed at the next slice even
        // when it does not report disposal. A cancellable PostDelayed would make slicing unnecessary.
        private const int k_TimeoutSliceMillis = 250;

        /// <summary>
        /// Completes when the request finishes, when <paramref name="timeout"/> passes
        /// first, or when the dispatcher is disposed before either. The timeout is waited out in
        /// slices of <see cref="DispatcherDelay"/>, driven by <see cref="IDispatcher.PostDelayed"/>
        /// rather than by re-posting through <see cref="IDispatcher.Post"/>, which may run its
        /// action at once on the main thread. The deadline counts real time: a thread timer never
        /// fires on WebGL (CS-3), and real time keeps <c>Time.timeScale</c> and paused scenes from
        /// stretching it (ASYNC-2). When a slice ends but the operation is already done,
        /// completion wins, so a reply that arrived while the app was paused is not taken for a
        /// timeout on the first frame after resume.
        /// </summary>
        private async Task<WaitEnd> WaitForOperation(UnityWebRequestAsyncOperation operation, TimeSpan? timeout)
        {
            var completed = new TaskCompletionSource<bool>();
            operation.completed += _ => completed.TrySetResult(true);

            // If already done (synchronous completion), set immediately.
            if (operation.isDone)
            {
                completed.TrySetResult(true);
            }

            if (completed.Task.IsCompleted || !(timeout > TimeSpan.Zero))
            {
                await completed.Task;
                return WaitEnd.Completed;
            }

            double due = Time.realtimeSinceStartupAsDouble + timeout.Value.TotalSeconds;
            while (true)
            {
                int remainingMillis = (int)Math.Ceiling((due - Time.realtimeSinceStartupAsDouble) * 1000.0);
                if (remainingMillis <= 0)
                {
                    return operation.isDone ? WaitEnd.Completed : WaitEnd.TimedOut;
                }

                using var stopSlice = new CancellationTokenSource();
                Task slice = DispatcherDelay.DelayAsync(
                    m_dispatcher, Math.Min(remainingMillis, k_TimeoutSliceMillis), stopSlice.Token);
                Task first = await Task.WhenAny(completed.Task, slice);
                stopSlice.Cancel();

                if (first == completed.Task || operation.isDone)
                {
                    return WaitEnd.Completed;
                }

                // A slice only ends cancelled before stopSlice when the dispatcher was disposed.
                if (slice.IsCanceled)
                {
                    return WaitEnd.DispatcherDisposed;
                }
            }
        }
    }
}

#endif
