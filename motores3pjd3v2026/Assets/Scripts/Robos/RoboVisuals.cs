using UnityEngine;

/// <summary>Utilitário para pintar um robô (usa MaterialPropertyBlock, então não altera o material original).</summary>
public static class RoboVisuals
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public static void Tint(GameObject root, Color color)
    {
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            renderers[i].SetPropertyBlock(block);
        }
    }

    /// <summary>Coloca o Animator do modelo de exibição em "parado, no chão".</summary>
    public static void SetIdlePose(GameObject root)
    {
        Animator[] animators = root.GetComponentsInChildren<Animator>();

        for (int i = 0; i < animators.Length; i++)
        {
            if (animators[i].runtimeAnimatorController == null)
            {
                continue;
            }

            animators[i].SetBool("Grounded", true);
            animators[i].SetFloat("MotionSpeed", 1f);
            animators[i].SetFloat("Speed", 0f);
        }
    }
}
