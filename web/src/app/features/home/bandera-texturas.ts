/** Carga un SVG propio, lo rasteriza en un canvas 2D (ancho x ancho/2) y lo sube como textura con mipmaps y anisotropía. */
export async function crearTexturaSvg(gl: WebGLRenderingContext, url: string, ancho: number): Promise<WebGLTexture | null> {
  const img = new Image();
  img.decoding = 'async';
  img.src = url;
  await img.decode();
  const lienzo = document.createElement('canvas');
  lienzo.width = ancho;
  lienzo.height = ancho / 2;
  const ctx = lienzo.getContext('2d');
  if (!ctx) return null;
  // La textura se estira a 2:1; el paño (1200:660) la vuelve a su proporción oficial, sin deformar el dibujo.
  ctx.drawImage(img, 0, 0, lienzo.width, lienzo.height);
  const tex = gl.createTexture();
  if (!tex) return null;
  gl.bindTexture(gl.TEXTURE_2D, tex);
  gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
  gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, lienzo);
  gl.generateMipmap(gl.TEXTURE_2D);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
  const aniso = gl.getExtension('EXT_texture_filter_anisotropic');
  if (aniso) {
    const max = gl.getParameter(aniso.MAX_TEXTURE_MAX_ANISOTROPY_EXT) as number;
    gl.texParameterf(gl.TEXTURE_2D, aniso.TEXTURE_MAX_ANISOTROPY_EXT, Math.min(8, max));
  }
  return tex;
}
