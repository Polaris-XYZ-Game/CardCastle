using System.Collections.Generic;
using UnityEngine;

public class PoolManager : EagerSingleton<PoolManager>
{
    private Dictionary<GameObject, Queue<GameObject>> poolDictionary = new Dictionary<GameObject, Queue<GameObject>>();
    private Dictionary<GameObject, Transform> poolRoots = new Dictionary<GameObject, Transform>();
    private readonly HashSet<GameObject> activeObjects = new HashSet<GameObject>();

    private void InitPoolIfNeeded(GameObject prefab)
    {
        if (!poolDictionary.ContainsKey(prefab))
        {
            poolDictionary.Add(prefab, new Queue<GameObject>());

            GameObject root = new GameObject($"Pool_{prefab.name}");
            root.transform.SetParent(this.transform);
            poolRoots.Add(prefab, root.transform);
        }
    }

    public void Prewarm(GameObject prefab, int count)
    {
        if (prefab == null) return;

        InitPoolIfNeeded(prefab);

        for (int i = 0; i < count; i++)
        {
            GameObject obj = CreateNewObject(prefab);
            Despawn(obj);
        }
    }

    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
        {
            Debug.LogError("PoolManager: 试图 Spawn 一个空的预制体！");
            return null;
        }

        InitPoolIfNeeded(prefab);

        GameObject objToSpawn = null;

        if (poolDictionary[prefab].Count > 0)
        {
            objToSpawn = poolDictionary[prefab].Dequeue();
        }
        else
        {
            objToSpawn = CreateNewObject(prefab);
        }

        PoolItem poolItem = objToSpawn.GetComponent<PoolItem>();
        poolItem.isPooled = false;

        objToSpawn.transform.position = position;
        objToSpawn.transform.rotation = rotation;
        objToSpawn.SetActive(true); 
        activeObjects.Add(objToSpawn);

        return objToSpawn;
    }

    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        PoolItem poolItem = obj.GetComponent<PoolItem>();

        if (poolItem == null || poolItem.originalPrefab == null)
        {
            Debug.LogWarning($"PoolManager: 物体 {obj.name} 没有 PoolItem 组件，无法回池，直接销毁！");
            activeObjects.Remove(obj);
            Destroy(obj);
            return;
        }

        if (poolItem.isPooled)
        {
            return; 
        }

        poolItem.isPooled = true;
        activeObjects.Remove(obj);
        obj.SetActive(false);

        if (poolRoots.ContainsKey(poolItem.originalPrefab))
        {
            obj.transform.SetParent(poolRoots[poolItem.originalPrefab]);
        }

        poolDictionary[poolItem.originalPrefab].Enqueue(obj);
    }

    public void DespawnAllActive()
    {
        List<GameObject> snapshot = new List<GameObject>(activeObjects);
        for (int i = 0; i < snapshot.Count; i++)
        {
            Despawn(snapshot[i]);
        }

        activeObjects.RemoveWhere(obj => obj == null);
    }

    public List<GameObject> GetActiveObjectsSnapshot()
    {
        activeObjects.RemoveWhere(obj => obj == null);
        return new List<GameObject>(activeObjects);
    }

    private GameObject CreateNewObject(GameObject prefab)
    {
        GameObject newObj = Instantiate(prefab);

        PoolItem poolItem = newObj.GetComponent<PoolItem>();

        if (poolItem == null)
        {
            poolItem = newObj.AddComponent<PoolItem>();
        }

        poolItem.originalPrefab = prefab;
        // 注意这里新建的物体暂时算作不在池子里（isPooled默认为false），后面 Despawn 时会改写

        if (poolRoots.ContainsKey(prefab))
        {
            newObj.transform.SetParent(poolRoots[prefab]);
        }

        return newObj;
    }
}
