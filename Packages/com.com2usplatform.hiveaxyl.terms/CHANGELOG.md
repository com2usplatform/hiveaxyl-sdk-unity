# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.0] - 2026-12-03

### Added

- Terms capability client (`ITermsService`): `GetTermsAsync` reads the terms to show for the player's country and language, `GetConsentStatusAsync` tells whether the consent screen is needed, `SaveConsentAsync` saves a consent, re-consent or withdrawal, `ListItemRevisionsAsync` / `GetItemRevisionAsync` read an item's earlier terms, `ListConsentHistoryAsync` reads the consent history, and `EraseConsentsAsync` erases a subject's consents. Registered with `b.AddTerms()`, which binds it to `https://core-api.hiveaxyl.com`; `b.AddTerms(baseUrl)` takes an explicit host. Server API: `/terms/v1/`.
- Typed terms outcomes: `ServiceNotFound`, `TermsNotFound`, `ItemRevisionNotFound`, `IdempotencyKeyReused`, `RequiredConsentDeclined`, `RequiredConsentMissing`, and `TermsOutdated`, whose `Outcome` carries the `TermId` and `Version` now in effect. Each implements its `I{Name}Outcome` marker.
