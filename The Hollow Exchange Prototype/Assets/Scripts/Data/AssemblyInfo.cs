using System.Runtime.CompilerServices;

// Definitions expose read-only public APIs. Tests and the editor seed builder fill them through internal Setup methods.
[assembly: InternalsVisibleTo("HollowExchange.Tests")]
[assembly: InternalsVisibleTo("HollowExchange.Editor")]
