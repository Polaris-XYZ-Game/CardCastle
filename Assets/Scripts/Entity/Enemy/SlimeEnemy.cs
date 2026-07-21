using UnityEngine;

public abstract class SlimeEnemy : EnemyBase
{
    private static Material effectMaterial;

    protected static Material GetEffectMaterial()
    {
        if (effectMaterial != null) return effectMaterial;

        Shader shader = Shader.Find("Sprites/Default");
        effectMaterial = shader != null ? new Material(shader) : null;
        return effectMaterial;
    }

    protected GameObject GetOriginalPrefab()
    {
        PoolItem poolItem = GetComponent<PoolItem>();
        return poolItem != null ? poolItem.originalPrefab : null;
    }
}
