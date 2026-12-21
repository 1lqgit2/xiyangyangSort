using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ParticleType
{
    Poof,
    EmojiAngry,
    EmojiHappy,
    EmojiDerp = 4,
    Stars = 3,
    Hearts = 5
}
public class ParticleManager : MonoBehaviour
{
    [SerializeField] private ParticleSystem[] poof, emojiAngry, emojiHappy, emojuDerp, stars, hearts;
    [SerializeField] private GameObject _arrow;

    private static ParticleManager _instance;
    public static ParticleManager Instance { get { return _instance; } set { _instance = value; } }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private ParticleSystem[] GetParticleArray(ParticleType particleType)
    {
        switch (particleType)
        {
            case ParticleType.Poof:
                return poof;
            case ParticleType.EmojiAngry:
                return emojiAngry;
            case ParticleType.EmojiHappy:
                return emojiHappy;
            case ParticleType.EmojiDerp:
                return emojuDerp;
            case ParticleType.Stars:
                return stars;
            case ParticleType.Hearts:
                return hearts;
            default:
                return null;
        }
    }

    private ParticleSystem PickParticle(ParticleType particleType)
    {
        ParticleSystem[] curentParticleArray = GetParticleArray(particleType);
        if (curentParticleArray == null || curentParticleArray.Length == 0)
        {
            Debug.LogWarning("ParticleManager: no particle prefab assigned for " + particleType + ", skipped.");
            return null;
        }

        ParticleSystem picked = null;
        int startIndex = Random.Range(0, curentParticleArray.Length);
        for (int i = 0; i < curentParticleArray.Length; i++)
        {
            ParticleSystem candidate = curentParticleArray[(startIndex + i) % curentParticleArray.Length];
            if (candidate != null)
            {
                picked = candidate;
                break;
            }
        }

        if (picked == null)
        {
            Debug.LogWarning("ParticleManager: all entries for " + particleType + " are null, skipped.");
        }
        return picked;
    }

    public void ShowParticle(ParticleType particleType, Vector3 particleTargetPosition)
    {
        ParticleSystem prefab = PickParticle(particleType);
        if (prefab == null) return;

        RandomSeed.Time();
        Instantiate(prefab, particleTargetPosition, Quaternion.identity, transform);
    }

    public void ShowParticle(ParticleType particleType, Vector3 particleTargetPosition, Transform newParent)
    {
        ParticleSystem prefab = PickParticle(particleType);
        if (prefab == null) return;

        RandomSeed.Time();
        Instantiate(prefab, particleTargetPosition, Quaternion.identity, newParent != null ? newParent : transform);
    }

    public void ShowCorrectSwipeArrow(Transform animalPosition)
    {
        if (animalPosition == null) return;

        if (_arrow == null)
        {
            _arrow = CreateFallbackArrow();
        }

        _arrow.SetActive(false);
        _arrow.transform.position = animalPosition.position;
        _arrow.transform.rotation = animalPosition.rotation;
        _arrow.SetActive(true);
    }

    /// <summary>
    /// Scene 中 ParticleManager 没有绑定 _arrow 时，运行时生成一个简单的 3D 箭头指示物（指向动物 forward 方向），
    /// 避免 UnassignedReferenceException，同时在场景里补上引用前也能正常提示正确滑动方向。
    /// </summary>
    private GameObject CreateFallbackArrow()
    {
        const float length = 0.9f;
        const float shaftHalfWidth = 0.11f;
        const float headHalfWidth = 0.3f;
        const float headStart = 0.5f;

        GameObject arrow = new GameObject("SwipeArrow_Auto");
        arrow.transform.SetParent(transform, false);

        Mesh mesh = new Mesh();
        mesh.name = "SwipeArrowMesh";
        mesh.vertices = new Vector3[]
        {
            new Vector3(-shaftHalfWidth, 0f, 0f),
            new Vector3(shaftHalfWidth, 0f, 0f),
            new Vector3(shaftHalfWidth, 0f, headStart),
            new Vector3(-shaftHalfWidth, 0f, headStart),
            new Vector3(-headHalfWidth, 0f, headStart),
            new Vector3(headHalfWidth, 0f, headStart),
            new Vector3(0f, 0f, length)
        };
        mesh.triangles = new int[]
        {
            0, 2, 1, 0, 3, 2,   // 箭杆（四边形拆成两个三角形）
            4, 6, 5             // 箭头
        };
        // 给每个三角形生成正反两面，保证任意角度可见
        int[] tris = mesh.triangles;
        int[] doubleSided = new int[tris.Length * 2];
        for (int i = 0; i < tris.Length; i += 3)
        {
            doubleSided[i] = tris[i];
            doubleSided[i + 1] = tris[i + 1];
            doubleSided[i + 2] = tris[i + 2];
            doubleSided[tris.Length + i] = tris[i];
            doubleSided[tris.Length + i + 1] = tris[i + 2];
            doubleSided[tris.Length + i + 2] = tris[i + 1];
        }
        mesh.triangles = doubleSided;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        MeshFilter filter = arrow.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;

        MeshRenderer renderer = arrow.AddComponent<MeshRenderer>();
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader != null)
        {
            Material material = new Material(shader);
            material.color = new Color(1f, 0.85f, 0.1f, 0.95f);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // 稍微抬高一点，避免被地面遮挡
        arrow.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        arrow.SetActive(false);
        return arrow;
    }
}
