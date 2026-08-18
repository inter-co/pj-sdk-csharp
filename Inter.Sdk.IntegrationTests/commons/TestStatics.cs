namespace Inter.Sdk.IntegrationTests;

using System.Collections;
using System.Reflection;
using Inter.Sdk;

public static class TestStatics
{
    // TokenUtils caches tokens statically, keyed by scope only: without a reset,
    // a token issued by WireMock would leak into the sandbox suite and vice versa.
    public static void ResetTokenCache()
    {
        FieldInfo field = typeof(TokenUtils).GetField("map",
            BindingFlags.NonPublic | BindingFlags.Static)!;
        ((IDictionary)field.GetValue(null)!).Clear();
    }
}
