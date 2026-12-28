# W3C XML Conformance Test Suite

The conformance tests use the [W3C XML Conformance Test Suite](https://www.w3.org/XML/Test/), version 20130923. The test project
downloads the archive into this directory when it is built for the first time and checks its hash.

The archive is not part of the repository because the license of James Clark's tests, which are part of the suite, does not allow
redistributing them in another form than the original archive.

Used are the tests for XML 1.0 (fifth edition) and Namespaces in XML 1.0. Tests for XML 1.1 and tests that only apply to earlier editions
are skipped.

- `valid`, `invalid`: the document is well-formed and must be accepted (MicroXml does not validate)
- `not-wf`: the document is not well-formed and must be rejected, unless the error can only be found by reading external entities
  (`ENTITIES` is not `none`), which MicroXml never does
- `error`: reporting the error is optional, but the parser must not crash
