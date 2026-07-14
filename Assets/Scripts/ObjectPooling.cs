using System.Collections.Generic;
using UnityEngine;

public class ObjectPooling : Singleton<ObjectPooling>
{
    private readonly Dictionary<GameObject, List<GameObject>> _poolObjt = new Dictionary<GameObject, List<GameObject>>();

    public GameObject getObj(GameObject objKey)
    {
        return GetObject(objKey);
    }

    public GameObject GetObject(GameObject objKey)
    {
        if (objKey == null)
        {
            Debug.LogError("ObjectPooling - Missing prefab key.");
            return null;
        }

        List<GameObject> pool = GetPool(objKey);
        foreach (GameObject pooledObject in pool)
        {
            if (pooledObject != null && !pooledObject.activeSelf)
            {
                return pooledObject;
            }
        }

        return CreateInstance(objKey, pool);
    }

    public T getObj<T>(GameObject objKey) where T : Component
    {
        GameObject obj = GetObject(objKey);
        return obj == null ? null : obj.GetComponent<T>();
    }

    public void CreatePool(GameObject keyObj, int size)
    {
        if (keyObj == null)
        {
            Debug.LogError("ObjectPooling - Missing prefab key.");
            return;
        }

        List<GameObject> pool = GetPool(keyObj);
        for (int i = pool.Count; i < size; i++)
        {
            CreateInstance(keyObj, pool);
        }
    }

    private List<GameObject> GetPool(GameObject keyObj)
    {
        if (!_poolObjt.TryGetValue(keyObj, out List<GameObject> pool))
        {
            pool = new List<GameObject>();
            _poolObjt.Add(keyObj, pool);
        }

        return pool;
    }

    private GameObject CreateInstance(GameObject prefab, List<GameObject> pool)
    {
        GameObject instance = Instantiate(prefab);
        instance.SetActive(false);
        pool.Add(instance);
        return instance;
    }
}
