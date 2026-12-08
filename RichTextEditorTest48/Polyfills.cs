// .NET Framework 4.8 に無い機能を補う（record と分解代入のため）
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}

namespace System.Collections.Generic
{
    internal static class KeyValuePairDeconstruction
    {
        public static void Deconstruct<TKey, TValue>(this KeyValuePair<TKey, TValue> pair, out TKey key, out TValue value)
        {
            key = pair.Key;
            value = pair.Value;
        }
    }
}
