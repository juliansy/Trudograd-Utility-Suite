using System;
using System.Collections.Generic;

namespace Trudograd.UtilitySuite.Modules.Interface
{
    // Adapted from Trudograd.NuclearEdition (MIT License, Copyright (c) 2020 Albeoris)
    public static class PersistentRandom
    {
        private static readonly Random Random = new Random();
        private static readonly Dictionary<String, Int32> Values = new Dictionary<String, Int32>();

        public static Int32 Get(String ownerId, Int32 minValue, Int32 maxValue)
        {
            if (!Values.TryGetValue(ownerId, out var result))
            {
                result = Random.Next(minValue, maxValue);
                Values.Add(ownerId, result);
            }
            return result;
        }
    }
}
