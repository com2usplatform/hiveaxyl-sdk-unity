# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- `ResendMailAsync` sends a mail again by its `MailId`. When the mail cannot be resent it returns the `MailAlreadyDispatched` outcome (the mail already reached its recipients) or `MailNotResendable` (the mail was revoked or has expired), with their `IMailAlreadyDispatchedOutcome` and `IMailNotResendableOutcome` markers.
- `DispatchedAt` on `Mail`, `MailResponseData` and `SentMailListItem`: when the mail finished dispatching to every recipient, null until then.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

### Changed

- The mail enums (`LanguageCode`, `MailContentType`, `MailStatus`, `MarkMailRequestTarget`, `ReceivedMailSearchRequestDirection`, `RecipientScope`, `SenderType`) in fields and query parameters now use a value type named after each, such as `MailContentTypeValue`, which keeps a string this SDK version does not define as the new `Unrecognized` member with its original text and sends it back unchanged. Assigning a member and comparing with `==` still compile, but a `switch` on the field or passing it where the enum type is expected no longer compiles. A request holding one of them with no value, such as a required one left unset or any one set to `Unspecified`, now fails with `InvalidArgument` before it is sent.
- `IMailboxService` gains `ResendMailAsync`, so a class that implements the interface itself, such as a test double, has to add the method to compile.
- The enums the mail types share are now one type each: `MailContentType`, `MailStatus`, `RecipientScope` and `SenderType` replace the per-type copies (`MailMailContentType`, `SendMailRequestRecipientScope`, `SentMailListItemMailStatus` and the rest, 13 in all). Their values are unchanged, but code that names an old enum type no longer compiles.

### Removed

- The `BroadcastMailNotAllowedForUser` outcome; the server no longer returns it. Code that matches on it no longer compiles.

### Fixed

- Stop repeating a path parameter's value inside the JSON request body. `MarkMailAsReadAsync` sent `mailRecipientId` in both the path and the body; it is now in the path only.
- Send a path parameter's value escaped, so a `/`, `?` or `#` in it no longer changes which resource the request addresses.
- Mark `SendMailAsync` idempotent, so the transport repeats it after a 5xx or a connection failure instead of only when the caller set the policy.
- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.0] - 2026-09-29

### Added

- Mailbox capability client (`IMailboxService`): send, list / retrieve / delete sent and received mail, mark-read, and recall. An attachment's `AttachmentType` is optional and starts at `"DEFAULT"`, so an attachment sent without a type is accepted. Registered with `b.AddMailbox()`, which binds it to the app host, `https://app-api.hiveaxyl.com`. Mailbox has no sandbox host, so there is no `sandbox:` overload; `b.AddMailbox(baseUrl)` takes an explicit host for any other environment.
