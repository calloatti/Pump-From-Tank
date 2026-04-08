using Timberborn.ModManagerScene;
using UnityEngine;

namespace Calloatti.PumpFromTank
{
  public class ModStarter : IModStarter
  {
    public static readonly string ModId = "calloatti.PumpFromTank";

    public void StartMod(IModEnvironment modEnvironment)
    {
      // Prints a helpful message to the Player.log so they know why it isn't doing anything
      Debug.Log($"[{ModId}] This mod has been integrated into 'TankToPump' and is now an empty dummy mod.");
    }
  }
}