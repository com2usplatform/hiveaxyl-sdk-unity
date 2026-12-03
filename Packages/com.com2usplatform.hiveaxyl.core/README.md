# Hive Axyl Core

Core infrastructure module for Hive Axyl SDK (Unity).

Provides foundation services: logging, session management, transport abstraction,
native bridge interface, configuration, threading dispatcher, serialization contracts,
and the canonical error/result types.

## Installation

Install from OpenUPM (`https://package.openupm.com`, scope
`com.com2usplatform.hiveaxyl`). The repository README has the full
`manifest.json` setup.

## Quick Start

```csharp
using Hive.Axyl.Core;
using Hive.Axyl.Core.Unity;

var config = CoreConfig.CreateBuilder("my-app").Build();

HiveBootstrap.Initialize(config);
```

`HiveBootstrap` (Unity adapter) assembles the platform adapters and
delegates to `HiveCore.Initialize`, so initialize through `HiveBootstrap`
rather than calling `HiveCore.Initialize` yourself. Once initialized, resolve
registered services with `HiveCore.Resolve<T>()` or `HiveCore.TryResolve<T>(out var service)`.

## Distribution

This package contains a **precompiled Core DLL** plus **Unity adapter source**.

> `Hive.Axyl.Core.Internal.dll` is the implementation assembly; the public
> `Hive.Axyl.Core` asmdef wraps it via `precompiledReferences` so adapter
> code can use Core internals via `[InternalsVisibleTo]`. Downstream code
> references `Hive.Axyl.Core` (the asmdef name), not the DLL.

The native libraries ship under `Runtime/Plugins/<platform>` (Android, iOS,
macOS, Windows, WebGL).

## WebGL

SDK requests on WebGL go through the browser's `fetch`, and the SDK sends each
one with `Cache-Control: max-age=0` so the browser cache never answers without
checking with the server. `Cache-Control` is not a CORS-safelisted header: a
gateway of your own in front of the SDK servers must allow it in
`Access-Control-Allow-Headers`, or the browser stops every SDK call at the
preflight request. A service worker runs before the browser cache.

Unity's **PWA** WebGL template with **Data Caching** enabled installs a service
worker that answers a GET from Cache Storage whenever it holds a response
stored for the same URL, whatever the cache headers say. SDK GET calls then
keep returning their first response, and a call whose URL holds no player ID
can return the previous account's data after another account signs in on the
same browser. In the template's `ServiceWorker.js`, send requests to the SDK
servers straight to the network:

```js
// The origins of the server URLs you register with the SDK.
const sdkOrigins = ['https://api.example.com'];

self.addEventListener('fetch', function (e) {
    // SDK calls skip Cache Storage; everything else keeps the template's caching.
    if (sdkOrigins.includes(new URL(e.request.url).origin)) {
        return;
    }
    e.respondWith((async function () {
        // ...the template's cache-first handler, unchanged...
    })());
});
```

Data Caching also keeps a response in Cache Storage, with its metadata in
IndexedDB, for each URL that the page's `cacheControl` function answers with
`must-revalidate` or `immutable`. The default function does that for the data
file and for URLs that contain `.bundle`. If your page sets its own
`cacheControl`, return `no-store` for SDK URLs.

## License

See [LICENSE.md](LICENSE.md).
