using UnityEngine;

public class PoolItem : MonoBehaviour
{
    [HideInInspector]
    public GameObject originalPrefab;

    [HideInInspector]
    public bool isPooled = false; 
}
