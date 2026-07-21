using UnityEngine;

public class EagerSingleton<T> : MonoBehaviour where T : MonoBehaviour
{
    private static T _instance;

    // 线程安全锁
    private static readonly object _lock = new object();

    // 安全标记：防止在程序退出或场景销毁时强行生成新的单例对象引发报错
    private static bool _applicationIsQuitting = false;

    public static T Instance
    {
        get
        {
            if (_applicationIsQuitting)
            {
                Debug.LogWarning($"[Singleton] 游戏正在退出，拒绝访问或创建单例 <{typeof(T)}>. 返回 null.");
                return null;
            }

            // 线程安全锁，防止多线程同时访问时创建出两个实例
            lock (_lock)
            {
                if (_instance == null)
                {
                    _instance = (T)FindObjectOfType(typeof(T));

                    if (_instance == null)
                    {
                        GameObject singletonObject = new GameObject();
                        _instance = singletonObject.AddComponent<T>();
                        singletonObject.name = "[Singleton] " + typeof(T).ToString();


                        Debug.Log($"[Singleton] 动态创建了单例 <{typeof(T)}>.");
                    }
                }
                return _instance;
            }
        }
    }

    public static T ExistingInstance => _instance;

    protected virtual void Awake()
    {
        if (_instance == null)
        {
            _instance = this as T;
        }
        else if (_instance != this)
        {
            Debug.LogWarning($"[Singleton] 场景中存在多个 <{typeof(T)}> 实例，已销毁多余的实例。");
            Destroy(gameObject);
        }
    }

    protected virtual void OnApplicationQuit()
    {
        _applicationIsQuitting = true;
    }

    protected virtual void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }
}
