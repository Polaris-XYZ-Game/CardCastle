using System.Collections;
using UnityEngine;

// 挂这个脚本的物体必须也有 PoolItem 脚本
[RequireComponent(typeof(PoolItem))]
public class AutoDespawn : MonoBehaviour
{
    [Tooltip("特效存活多长时间后自动回收？（秒）")]
    public float lifeTime = 1.0f;

    private void OnEnable()
    {
        StartCoroutine(DespawnRoutine());
    }

    private IEnumerator DespawnRoutine()
    {
        yield return new WaitForSeconds(lifeTime);

        if (PoolManager.Instance != null)
        {
            PoolManager.Instance.Despawn(gameObject);
        }
        else
        {
            // 如果是在没启动 PoolManager 的测试场景里，就直接隐藏或销毁
            gameObject.SetActive(false); 
        }
    }
}
