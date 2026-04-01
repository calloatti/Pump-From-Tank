using HarmonyLib;
using Timberborn.ModManagerScene;
using UnityEngine;

namespace Calloatti.PumpFromTank
{
  public class ModStarter : IModStarter
  {
    public static readonly string ModId = "calloatti.PumpFromTank";

    public void StartMod(IModEnvironment modEnvironment)
    {
      Harmony harmony = new Harmony(ModId);
      harmony.PatchAll();
      Debug.Log($"[{ModId}] Harmony patches applied successfully.");
    }
  }
}