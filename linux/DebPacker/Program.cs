using System.Formats.Tar;
using System.IO.Compression;
using System.Text;

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: DebPacker <outDeb> <pkgDir> <binaryPath> <iconPath>");
    return 1;
}

string outDebPath = args[0];
string pkgDir = args[1];
string binaryPath = args[2];
string iconPath = args[3];

string controlText = File.ReadAllText(Path.Combine(pkgDir, "control"));
string postinstText = File.ReadAllText(Path.Combine(pkgDir, "postinst"));
string rulesText = File.ReadAllText(Path.Combine(pkgDir, "99-mainpad.rules"));
string desktopText = File.ReadAllText(Path.Combine(pkgDir, "mainpad.desktop"));

byte[] debianBinary = Encoding.ASCII.GetBytes("2.0\n");

byte[] controlTarGz = BuildTarGz(writer =>
{
    WriteTextEntry(writer, "./control", controlText, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
    WriteTextEntry(writer, "./postinst", postinstText, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
});

byte[] dataTarGz = BuildTarGz(writer =>
{
    WriteDirEntry(writer, "./usr/");
    WriteDirEntry(writer, "./usr/bin/");
    WriteFileEntry(writer, "./usr/bin/mainpad", binaryPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);

    WriteDirEntry(writer, "./etc/");
    WriteDirEntry(writer, "./etc/udev/");
    WriteDirEntry(writer, "./etc/udev/rules.d/");
    WriteTextEntry(writer, "./etc/udev/rules.d/99-mainpad.rules", rulesText, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

    WriteDirEntry(writer, "./usr/share/");
    WriteDirEntry(writer, "./usr/share/applications/");
    WriteTextEntry(writer, "./usr/share/applications/mainpad.desktop", desktopText, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);

    if (File.Exists(iconPath))
    {
        WriteDirEntry(writer, "./usr/share/icons/");
        WriteDirEntry(writer, "./usr/share/icons/hicolor/");
        WriteDirEntry(writer, "./usr/share/icons/hicolor/256x256/");
        WriteDirEntry(writer, "./usr/share/icons/hicolor/256x256/apps/");
        WriteFileEntry(writer, "./usr/share/icons/hicolor/256x256/apps/mainpad.png", iconPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
    }
});

using var fs = File.Create(outDebPath);
byte[] magic = Encoding.ASCII.GetBytes("!<arch>\n");
fs.Write(magic);

WriteArMember(fs, "debian-binary", debianBinary);
WriteArMember(fs, "control.tar.gz", controlTarGz);
WriteArMember(fs, "data.tar.gz", dataTarGz);

Console.WriteLine($"Created Debian package: {outDebPath}");
return 0;

static byte[] BuildTarGz(Action<TarWriter> populate)
{
    using var ms = new MemoryStream();
    using (var gz = new GZipStream(ms, CompressionLevel.Optimal, leaveOpen: true))
    using (var tar = new TarWriter(gz, TarEntryFormat.Ustar, leaveOpen: true))
    {
        populate(tar);
    }
    return ms.ToArray();
}

static void WriteDirEntry(TarWriter writer, string name)
{
    var entry = new UstarTarEntry(TarEntryType.Directory, name)
    {
        Mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
               UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
               UnixFileMode.OtherRead | UnixFileMode.OtherExecute
    };
    writer.WriteEntry(entry);
}

static void WriteTextEntry(TarWriter writer, string name, string content, UnixFileMode mode)
{
    byte[] bytes = Encoding.UTF8.GetBytes(content.Replace("\r\n", "\n"));
    using var data = new MemoryStream(bytes);
    var entry = new UstarTarEntry(TarEntryType.RegularFile, name)
    {
        Mode = mode,
        DataStream = data
    };
    writer.WriteEntry(entry);
}

static void WriteFileEntry(TarWriter writer, string name, string filePath, UnixFileMode mode)
{
    using var fs = File.OpenRead(filePath);
    var entry = new UstarTarEntry(TarEntryType.RegularFile, name)
    {
        Mode = mode,
        DataStream = fs
    };
    writer.WriteEntry(entry);
}

static void WriteArMember(Stream output, string name, byte[] data)
{
    string header = $"{name,-16}{"0",-12}{"0",-6}{"0",-6}{"100644",-8}{data.Length,-10}`\n";
    output.Write(Encoding.ASCII.GetBytes(header));
    output.Write(data);
    if ((data.Length & 1) == 1)
    {
        output.WriteByte((byte)'\n');
    }
}
