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
                // Tables 3.4-3.6 of SO 153-34.21.122-2003 give the same zones as the SN 4.04.03 calculation of the application
                case CalculationMethod.SO_153_34_21_122:
                    return OperationResult<ILightningProtectionService>.Ok(new SN_4_04_03.LightningProtectionService());

                case CalculationMethod.RD_34_21_122:
                    return OperationResult<ILightningProtectionService>.Ok(new RD_34_21_122.LightningProtectionService());

                default:
                    return OperationResult<ILightningProtectionService>.Fail(
                        string.Format(CultureInfo.InvariantCulture, "Calculation method '{0}' is not supported.", method));
            }
        }
    }
}
