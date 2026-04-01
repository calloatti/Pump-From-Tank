using Bindito.Core;

namespace Calloatti.PumpFromTank
{
  [Context("Game")]
  public class ModConfigurator : Configurator
  {
    protected override void Configure()
    {
      Bind<PumpFromTankManager>().AsSingleton();
    }
  }
}