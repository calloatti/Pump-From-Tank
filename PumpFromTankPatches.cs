using HarmonyLib;
using System.Collections.Generic;
using Timberborn.BlockSystem;
using Timberborn.Goods;
using Timberborn.InventorySystem;
using Timberborn.Stockpiles;
using Timberborn.WaterBuildings;
using UnityEngine;

namespace Calloatti.PumpFromTank
{
  [HarmonyPatch]
  public static class PumpFromTankPatches
  {
    private const float VolToGood = 5.0f;
    private const float WorldUnitsPerGood = 0.2f;

    [HarmonyPatch(typeof(WaterMover), "IsWaterFlowPossible")]
    [HarmonyPostfix]
    public static void IsWaterFlowPossible_Postfix(WaterMover __instance, ref bool __result)
    {
      if (PumpFromTankManager.ActivePairs.TryGetValue(__instance, out var tank))
      {
        bool hasFluid = (__instance.CleanWaterMovement && tank.AmountInStock("Water") > 0) ||
                        (__instance.ContaminatedWaterMovement && tank.AmountInStock("Badwater") > 0);
        __result = hasFluid;
      }
    }

    [HarmonyPatch(typeof(WaterInputCoordinates), "IsTileOccupied")]
    [HarmonyPrefix]
    public static bool IsTileOccupied_Prefix(WaterInputCoordinates __instance, Vector3Int coordinates, ref bool __result, IBlockService ____blockService)
    {
      if (coordinates.z < 0) { __result = true; return false; }

      // FIX: Removed .ToList() to prevent memory allocation / Garbage Collection stutter
      IEnumerable<BlockObject> objects = ____blockService.GetObjectsAt(coordinates);

      foreach (var obj in objects)
      {
        if (obj.GameObject == __instance.GameObject) continue;

        var s = obj.GetComponent<Stockpile>();
        if (s != null && s.WhitelistedGoodType == "Liquid")
        {
          if (coordinates.z >= obj.CoordinatesAtBaseZ.z) { __result = false; return false; }
        }
        if (!obj.Overridable && !obj.HasComponent<PipeIntersectionAllowerSpec>()) { __result = true; return false; }
      }
      return true;
    }

    // FIX: Added back the visual pipe update to prevent visually stubby pipes on save load
    [HarmonyPatch(typeof(WaterInputPipe), "InitializeEntity")]
    [HarmonyPostfix]
    public static void WaterInputPipe_Initialize_Postfix(WaterInputPipe __instance)
    {
      Traverse.Create(__instance).Method("UpdatePipe").GetValue();
    }

    [HarmonyPatch(typeof(WaterInput), "RemoveCleanWater")]
    [HarmonyPrefix]
    public static bool RemoveCleanWater_Prefix(WaterInput __instance)
    {
      // FIX: Safe null check to prevent ArgumentNullException crash
      var mover = __instance.GetComponent<WaterMover>();
      if (mover == null) return true;
      return !PumpFromTankManager.ActivePairs.ContainsKey(mover);
    }

    [HarmonyPatch(typeof(WaterInput), "RemoveContaminatedWater")]
    [HarmonyPrefix]
    public static bool RemoveContaminatedWater_Prefix(WaterInput __instance)
    {
      // FIX: Safe null check to prevent ArgumentNullException crash
      var mover = __instance.GetComponent<WaterMover>();
      if (mover == null) return true;
      return !PumpFromTankManager.ActivePairs.ContainsKey(mover);
    }

    [HarmonyPatch(typeof(WaterMover), "MoveWater")]
    [HarmonyPrefix]
    public static bool MoveWater_Prefix(WaterMover __instance, float waterAmount)
    {
      if (!PumpFromTankManager.ActivePairs.TryGetValue(__instance, out var tank)) return true;

      var output = __instance.GetComponent<WaterOutput>();
      var acc = PumpFromTankManager.Accumulators[__instance];

      string goodId = (!__instance.CleanWaterMovement || (tank.AmountInStock("Water") == 0 && __instance.ContaminatedWaterMovement)) ? "Badwater" : "Water";

      if (!acc.FluidFractions.ContainsKey(goodId)) acc.FluidFractions[goodId] = 0f;

      // 1. Fill the internal pipe buffer if it doesn't have enough for this tick's output
      while (acc.FluidFractions[goodId] < waterAmount)
      {
        if (tank.AmountInStock(goodId) >= 1)
        {
          // Pull 1 item from the tank
          tank.Take(new GoodAmount(goodId, 1));
          // Add 0.2 world units to our internal buffer
          acc.FluidFractions[goodId] += WorldUnitsPerGood;
        }
        else
        {
          // Tank is empty, we can't fill the buffer anymore
          break;
        }
      }

      // 2. Determine how much we can smoothly pump into the world this tick
      // It will either be the full waterAmount, or whatever is left in the buffer if the tank just ran dry
      float amountToPump = Mathf.Min(waterAmount, acc.FluidFractions[goodId]);

      // 3. Smoothly pour it into the world simulation
      if (amountToPump > 0f)
      {
        if (goodId == "Water") output.AddWater(amountToPump, 0f);
        else output.AddWater(0f, amountToPump);

        // Deduct what we just poured out from our internal buffer
        acc.FluidFractions[goodId] -= amountToPump;
      }

      return false; // Skip vanilla logic
    }
  }
}