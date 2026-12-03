# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- Every domain outcome now implements a marker interface — 7 marker interfaces, `IFunctionNotFoundOutcome`, `IInvalidParameterOutcome`, … — declared once in the package namespace and implemented by the outcome's nested type on every method that returns it, so one `is` check covers all of them. Existing types are unchanged.

### Fixed

- Include property descriptions that were missing from the doc comments of some generated fields and from the API reference.

## [1.0.0] - 2026-09-29

### Added

- TCB (Tencent CloudBase) capability client (`ITcbService`): execute a Cloud Function stored on TCB. Registered with `b.AddTcb()`, which binds it to the app host, `https://app-api.hiveaxyl.com`. TCB has no sandbox host, so there is no `sandbox:` overload; `b.AddTcb(baseUrl)` takes an explicit host for any other environment.
