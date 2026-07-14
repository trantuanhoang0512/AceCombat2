using UnityEngine;

public class SpawnerManager : MonoBehaviour
{
    [Header("Bullet Plane")]
    [SerializeField] GameObject _bullet;
    [SerializeField] int _objNum;

    [Header("Missle Plane")]
    [SerializeField] GameObject _misslePlane;
    [SerializeField] int _objMisslePlane;

    [Header("Missle Enemy")]
    [SerializeField] GameObject _missleEnemy;
    [SerializeField] int _objMissleEnemy;

    [Header("Bullet Enemy")]
    [SerializeField] GameObject _bulletEnemy;
    [SerializeField] int _objBulletEnemy;

    [Header("Chaff")]
    [SerializeField] GameObject _chaff;
    [SerializeField] int _objChaff;

    [Header("Enemy")]
    [SerializeField] GameObject _enemy;
    [SerializeField] int _objEnemy;

    private void Start()
    {
        ObjectPooling pool = ObjectPooling.Instance;
        if (pool == null)
        {
            Debug.LogError("SpawnerManager - Missing ObjectPooling in scene.");
            return;
        }

        pool.CreatePool(_bullet, _objNum);
        pool.CreatePool(_misslePlane, _objMisslePlane);
        pool.CreatePool(_missleEnemy, _objMissleEnemy);
        pool.CreatePool(_bulletEnemy, _objBulletEnemy);
        pool.CreatePool(_chaff, _objChaff);
        pool.CreatePool(_enemy, _objEnemy);
    }
}
