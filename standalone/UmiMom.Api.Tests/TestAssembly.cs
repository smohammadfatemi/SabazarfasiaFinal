using Xunit;

// UMI-MOM tests configure process-wide bootstrap and SQLite environment variables.
// Serial execution prevents one test fixture from clearing another fixture's settings.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
