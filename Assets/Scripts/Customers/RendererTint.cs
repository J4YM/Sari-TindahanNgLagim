using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Colours a renderer without creating a new material for it (cheaper on phones, and it does not
    /// leak materials in edit mode). Used for the placeholder capsules until real models exist.
    /// </summary>
    public static class RendererTint
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
        private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in shaders

        public static void SetColor(Renderer renderer, Color color)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            renderer.SetPropertyBlock(block);
        }
    }
}
