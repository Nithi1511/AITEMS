namespace AITEMS.Web.Services.Export;

/// <summary>The company banner (logo with the company name) placed at the top of every exported file.</summary>
public sealed class ExportBranding
{
    /// <summary>The banner as a PNG, or null when the file is missing; exports are then written without it.</summary>
    public byte[]? Logo { get; }
    public int LogoWidth { get; }
    public int LogoHeight { get; }

    public ExportBranding(IWebHostEnvironment environment)
        : this(Read(Path.Combine(environment.WebRootPath, "img", "logo.png"))) { }

    public ExportBranding(byte[]? logo)
    {
        // A PNG starts with an 8-byte signature and its first block holds the width and height (big-endian).
        if (logo is not { Length: > 24 } || logo[1] != 'P' || logo[2] != 'N' || logo[3] != 'G') return;
        Logo = logo;
        LogoWidth = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(logo.AsSpan(16, 4));
        LogoHeight = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(logo.AsSpan(20, 4));
    }

    private static byte[]? Read(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
}
