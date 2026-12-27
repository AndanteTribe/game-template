namespace GameTemplate.Unity.Initializer;

[Flags]
internal enum PlayerSetting : byte
{
    None = 0,
    ProductGuid = 1 << 0,
    CompanyName = 1 << 1,
    ProductName = 1 << 2,
    OverrideDefaultApplicationIdentifier = 1 << 3,
    MetroPackageName = 1 << 4,
    MetroApplicationDescription = 1 << 5,
    All = ProductGuid | CompanyName | ProductName | OverrideDefaultApplicationIdentifier | MetroPackageName | MetroApplicationDescription
}

internal static class PlayerSettingExtensions
{
    extension(PlayerSetting)
    {
        public static PlayerSetting FromKey(ReadOnlySpan<byte> key) => key switch
        {
            _ when key.SequenceEqual("productGUID"u8) => PlayerSetting.ProductGuid,
            _ when key.SequenceEqual("companyName"u8) => PlayerSetting.CompanyName,
            _ when key.SequenceEqual("productName"u8) => PlayerSetting.ProductName,
            _ when key.SequenceEqual("overrideDefaultApplicationIdentifier"u8) => PlayerSetting.OverrideDefaultApplicationIdentifier,
            _ when key.SequenceEqual("metroPackageName"u8) => PlayerSetting.MetroPackageName,
            _ when key.SequenceEqual("metroApplicationDescription"u8) => PlayerSetting.MetroApplicationDescription,
            _ => PlayerSetting.None
        };
    }
}