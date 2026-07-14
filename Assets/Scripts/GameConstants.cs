using UnityEngine;

public static class GameTags
{
    public const string Player = "Player";
    public const string Enemy = "Enemy";
    public const string Bullet = "Bullet";
    public const string BulletEnemy = "BulletEnemy";
    public const string TargetLock = "TargetLock";
    public const string MisslePlan = "MisslePlan";
    public const string MissleEnemy = "MissleEnemy";
    public const string Check = "Check";
    public const string Ground = "Ground";
    public const string Sphere = "Sphere";
}

public static class SceneIndexes
{
    public const int Menu = 0;
    public const int Game1 = 1;
    public const int Game2 = 2;
    public const int Game3 = 3;
    public const int Game4 = 4;
    public const int Tutorial = 5;
    public const int Introduction = 6;
    public const int EndGame = 7;
}

public static class SoundNames
{
    public const string Background = "BackGround";
    public const string Fly = "Fly";
    public const string Kill = "Kill";
    public const string Shoot = "Shoot";
    public const string LaunchMissle = "LaunchMissle";
    public const string TargetLocking = "TargetLocking";
    public const string Win = "Win";
    public const string Lose = "Lose";
}

public static class RigidbodyUtility
{
    public static Rigidbody Reset(GameObject obj)
    {
        if (obj == null || !obj.TryGetComponent(out Rigidbody rigidbody))
        {
            return null;
        }

        rigidbody.velocity = Vector3.zero;
        rigidbody.angularVelocity = Vector3.zero;
        return rigidbody;
    }
}
