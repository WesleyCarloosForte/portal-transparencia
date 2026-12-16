using TransparenciaPuertoAdela.Domain.Archivos.Validacion;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ValidadorMp4Tests
{
    private static byte[] Mp4(int tam = 24, string tipo = "ftyp")
    {
        var b = new byte[Math.Max(tam, 24)];
        b[3] = (byte)tam;
        System.Text.Encoding.ASCII.GetBytes(tipo).CopyTo(b, 4);
        System.Text.Encoding.ASCII.GetBytes("isom").CopyTo(b, 8);
        return b;
    }

    [Fact]
    public void Mp4_con_caja_ftyp_se_acepta()
    {
        using var f = new ArchivoFalso();
        var r = ValidadorArchivos.Validar(f.Crear(Mp4()), "video.MP4", null, false, null);
        Assert.Equal("mp4", r.Valor!.TipoValidado);
        Assert.Equal("video/mp4", r.Valor.MimeType);
    }

    [Fact]
    public void Mp4_con_firma_falsa_extension_distinta_o_tamano_de_caja_invalido_se_rechaza()
    {
        using var f = new ArchivoFalso();
        Assert.False(ValidadorArchivos.Validar(f.Crear(Mp4(tipo: "moov")), "v.mp4", null, false, null).EsOk);
        Assert.False(ValidadorArchivos.Validar(f.Crear("no es un video"u8.ToArray()), "v.mp4", null, false, null).EsOk);
        Assert.False(ValidadorArchivos.Validar(f.Crear(Mp4()), "v.pdf", null, false, null).EsOk);
        Assert.False(ValidadorArchivos.Validar(f.Crear(Mp4(tam: 200)[..24]), "v.mp4", null, false, null).EsOk); // caja mayor que el archivo
    }
}
