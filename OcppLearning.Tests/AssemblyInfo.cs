using Xunit;

// LiteDB uses a process-wide global BsonMapper. Running test classes in parallel
// can race on it (and on shared in-memory databases), causing flaky failures.
// The suite is tiny and fast, so we simply run it serially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
