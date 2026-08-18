using Xunit;

// The library holds non-thread-safe static state (InterSdk logger, TokenUtils
// cache, HttpUtils.LastUrl); parallel test classes race on it, so tests must
// run sequentially.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
