using System.Runtime.CompilerServices;

// Run state is read-only to everything outside Core. Core's own services change it through internal methods,
// and tests (and editor tools) are allowed to as well.
[assembly: InternalsVisibleTo("HollowExchange.Tests")]
[assembly: InternalsVisibleTo("HollowExchange.Editor")]
