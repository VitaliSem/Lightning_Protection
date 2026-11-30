using System.Globalization;
using LP.Core.Enums;
using LP.Core.Interfaces;
using LP.Core.Models.Base;

namespace LP.Core.Services
{
    public static class LightningProtectionServiceFactory
    {
        public static OperationResult<ILightningProtectionService> Create(CalculationMethod method)
        {
            switch (method)
            {
                case CalculationMethod.SN_4_04_03:
                    return OperationResult<ILightningProtectionService>.Ok(new SN_4_04_03.LightningProtectionService());

                default:
                    return OperationResult<ILightningProtectionService>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "Calculation method '{0}' is not supported.", method));
            }
        }
    }
}
