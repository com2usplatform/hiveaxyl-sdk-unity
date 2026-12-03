# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- Every domain outcome now implements a marker interface — 2 marker interfaces, `IResourceNotInScopeOutcome`, `IInvalidSubjectOutcome` — declared once in the package namespace and implemented by the outcome's nested type on every method that returns it, so one `is` check covers all of them. Existing types are unchanged.
- Show the validation conditions the server API declares for a field in its generated doc comment and in the API reference, as a fixed phrase followed by the original keyword, such as `at least 1 (minimum: 1)`.

### Changed

- `LanguageCode` and `UpsertTokenRequestProviderType` fields now use `LanguageCodeValue` and `UpsertTokenRequestProviderTypeValue`, which keep a string this SDK version does not define as the new `Unrecognized` member with its original text and send it back unchanged. Assigning a member and comparing with `==` still compile, but a `switch` on the field or passing it where the enum type is expected no longer compiles. A request holding one of them with no value, such as a required one left unset or any one set to `Unspecified`, now fails with `InvalidArgument` before it is sent.

### Fixed

- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.0] - 2026-09-29

### Added

- Push capability client (`IPushService`): register / sync a push token, change its language and receive-consent, and unbind the identifier. Registered with `b.AddPush()`, which binds it to the app host, `https://app-api.hiveaxyl.com`. Push has no sandbox host, so there is no `sandbox:` overload; `b.AddPush(baseUrl)` takes an explicit host for any other environment.
