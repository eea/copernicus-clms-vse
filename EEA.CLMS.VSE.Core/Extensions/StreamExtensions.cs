namespace EEA.CLMS.VSE.Core.Extensions;

public static class StreamExtensions
{
    public static string ConvertToBase64String(this Stream stream)
    {
        byte[] bytes;
        using (var memoryStream = new MemoryStream())
        {
            stream.CopyTo(memoryStream);
            bytes = memoryStream.ToArray();
        }

        return Convert.ToBase64String(bytes);
    }
}
