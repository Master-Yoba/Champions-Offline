# Security Policy

## Scope

Marvel Champions: Offline Edition runs entirely on your own machine: a local
rules engine, a local web host, and device-local apps. It does not run a public
server and does not transmit your game data anywhere by default.

The parts most in scope for a security review are:

- The local web host (`src/Host/`) and its `/api/*` endpoints.
- The card-asset download and verification path (`scripts/fetch-assets.py` and
  the launcher's asset archive).
- Parsing of imported data (deck lists, saved scenarios, replay files).

Note: the recovered browser client (`src/Client/`, `vendor/client/`) is
third-party code carried for compatibility; where possible, report issues there
to its original authors.

## Supported versions

| Version | Supported          |
| ------- | ------------------ |
| 0.3.x   | :white_check_mark: |
| < 0.3   | :x:                |

## Reporting a vulnerability

**Please do not open a public issue for security vulnerabilities.**

Report privately through the repository's
[Security tab](https://github.com/Master-Yoba/Champions-Offline/security)
(private vulnerability reporting, where enabled), or contact the maintainer
[@Master-Yoba](https://github.com/Master-Yoba) on GitHub.

You can expect a response as quickly as possible. We will coordinate a fix and
a disclosure timeline with you before any public release.

Thank you for helping keep players and their data safe.