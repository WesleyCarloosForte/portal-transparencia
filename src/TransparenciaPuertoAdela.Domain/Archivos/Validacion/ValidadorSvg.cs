using System.Xml;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>
/// SVG por contenido: XML bien formado con raiz <c>svg</c>, sin DTD ni entidades, sin instrucciones de proceso y sin
/// contenido activo (script, foreignObject, atributos on*, animaciones de href, referencias externas, CSS con url externa).
/// Solo valida: nunca modifica ni "sanea" el original.
/// </summary>
public static class ValidadorSvg
{
    public const long TamanoMaximoBytes = 5L * 1024 * 1024;
    public const int ProfundidadMaxima = 256;
    public const int ElementosMaximos = 100_000;
    private const string NamespaceSvg = "http://www.w3.org/2000/svg";

    private static readonly HashSet<string> ElementosProhibidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "script", "foreignObject", "iframe", "object", "embed", "audio", "video", "canvas", "handler", "listener",
    };

    public static string? Validar(Stream f)
    {
        if (f.Length > TamanoMaximoBytes)
        {
            return "El SVG supera el tamano maximo admitido para validar (5 MB).";
        }

        f.Position = 0;
        var ajustes = new XmlReaderSettings
        {
            // Prohibit: cualquier DOCTYPE (DTD, entidades internas o externas) lanza XmlException; nada se resuelve.
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersFromEntities = 0,
            MaxCharactersInDocument = TamanoMaximoBytes * 2,
            IgnoreComments = true,
        };

        try
        {
            using var r = XmlReader.Create(f, ajustes);
            var raizVista = false;
            var enEstilo = false;
            var elementos = 0;
            while (r.Read())
            {
                switch (r.NodeType)
                {
                    case XmlNodeType.DocumentType:
                        return "El SVG no puede declarar DTD ni entidades.";
                    case XmlNodeType.ProcessingInstruction:
                        return "El SVG no puede contener instrucciones de proceso.";
                    case XmlNodeType.EntityReference:
                        return "El SVG no puede usar referencias a entidades.";
                    case XmlNodeType.Element:
                        if (!raizVista)
                        {
                            raizVista = true;
                            if (r.LocalName != "svg" || r.NamespaceURI != NamespaceSvg)
                            {
                                return "La raiz del archivo no es un elemento svg valido.";
                            }
                        }

                        if (++elementos > ElementosMaximos)
                        {
                            return $"El SVG tiene demasiados elementos (maximo {ElementosMaximos}).";
                        }

                        if (r.Depth >= ProfundidadMaxima)
                        {
                            return $"El SVG tiene demasiados niveles de anidamiento (maximo {ProfundidadMaxima}).";
                        }

                        var error = RevisarElemento(r);
                        if (error is not null)
                        {
                            return error;
                        }

                        enEstilo = r.LocalName == "style" && !r.IsEmptyElement;
                        break;
                    case XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace:
                        if (enEstilo && CssPeligroso(r.Value))
                        {
                            return "El SVG contiene CSS con referencias externas o activas.";
                        }

                        break;
                    case XmlNodeType.EndElement:
                        enEstilo = false;
                        break;
                }
            }

            return raizVista ? null : "El SVG no tiene elemento raiz.";
        }
        catch (XmlException)
        {
            return "El SVG no es XML bien formado, o declara DTD o entidades, que no se admiten.";
        }
    }

    private static string? RevisarElemento(XmlReader r)
    {
        if (ElementosProhibidos.Contains(r.LocalName))
        {
            return $"El SVG contiene el elemento activo <{r.LocalName}>, que no se admite.";
        }

        if (!r.HasAttributes)
        {
            return null;
        }

        var atributoAnimado = r.GetAttribute("attributeName");
        if (atributoAnimado is not null
            && (atributoAnimado.Contains("href", StringComparison.OrdinalIgnoreCase)
                || atributoAnimado.StartsWith("on", StringComparison.OrdinalIgnoreCase)))
        {
            return "El SVG anima atributos de referencia o eventos, que no se admite.";
        }

        while (r.MoveToNextAttribute())
        {
            var nombre = r.LocalName;
            var valor = r.Value;
            if (nombre.StartsWith("on", StringComparison.OrdinalIgnoreCase))
            {
                return $"El SVG contiene el atributo de evento '{nombre}', que no se admite.";
            }

            if (nombre.Equals("href", StringComparison.OrdinalIgnoreCase) && !valor.TrimStart().StartsWith('#'))
            {
                return "El SVG contiene referencias externas (href), que no se admiten.";
            }

            if (nombre.Equals("style", StringComparison.OrdinalIgnoreCase) && CssPeligroso(valor))
            {
                return "El SVG contiene CSS con referencias externas o activas.";
            }

            if (valor.Contains("javascript:", StringComparison.OrdinalIgnoreCase)
                || (!nombre.Equals("style", StringComparison.OrdinalIgnoreCase) && UrlNoLocal(valor)))
            {
                return "El SVG contiene referencias externas o activas.";
            }
        }

        r.MoveToElement();
        return null;
    }

    /// <summary>url(...) permitida solo hacia fragmentos locales (#id); cualquier @import o expression() se rechaza.</summary>
    private static bool CssPeligroso(string css) =>
        css.Contains('\\') // los escapes CSS (\75rl, \@import...) evitan los filtros de texto: se rechazan
        || css.Contains("@import", StringComparison.OrdinalIgnoreCase)
        || css.Contains("expression(", StringComparison.OrdinalIgnoreCase)
        || css.Contains("javascript:", StringComparison.OrdinalIgnoreCase)
        || css.Contains("behavior:", StringComparison.OrdinalIgnoreCase)
        || css.Contains("-moz-binding", StringComparison.OrdinalIgnoreCase)
        || UrlNoLocal(css);

    private static bool UrlNoLocal(string texto)
    {
        var i = 0;
        while ((i = texto.IndexOf("url(", i, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var resto = texto[(i + 4)..].TrimStart(' ', '\t', '\r', '\n', '\'', '"');
            if (!resto.StartsWith('#'))
            {
                return true;
            }

            i += 4;
        }

        return false;
    }
}
