using UnityEngine;

public class NavigationTile : MonoBehaviour
{
    [SerializeField] private bool _isEmployed;
    [SerializeField] private NavigationTile[] neighborTiles = new NavigationTile[4];
    private Renderer _renderer;
    private string _ownersName;

    public bool Employed => _isEmployed;
    public string OwnersName => _ownersName;

    private void Awake()
    {
        _renderer = GetComponentInChildren<Renderer>();
    }

    private void Start()
    {
        GetNeighbors();
    }

    public void SetEmployedWithNeighbors(bool isEmployed, string name)
    {
        SetEmployed(isEmployed, name);
        SetEmployedNeighbor(isEmployed, name);
    }

    private void SetEmployed(bool isEmployed, string name)
    {
        if (isEmployed)
        {
            if(!_isEmployed || _ownersName == name)
            {
                //_renderer.material.color = Color.red;
                _ownersName = name;
            }
        }
        else
        {
            //_renderer.material.color = Color.white;
            _ownersName = null;
        }
        _isEmployed = isEmployed;
    }
    private void SetEmployedNeighbor(bool isEmployed, string name)
    {
        for(int i = 0; i < neighborTiles.Length; i++)
        {
            if(neighborTiles[i] != null)
            {
                neighborTiles[i].SetEmployed(isEmployed, name);
            }
        }
    }

    private void GetNeighbors()
    {
        int neighborsCount = 0;
        for(int i = 0; i < neighborTiles.Length; i++)
        {
            float angle = 90 * i * Mathf.PI / 180f;
            float x = Mathf.Cos(angle);
            float y = Mathf.Sin(angle);
            Vector3 direction = new Vector3(x, 0f, y);
            if (Physics.Raycast(transform.position + Vector3.down * 0.5f, direction, out RaycastHit hit, 1f) && 
                hit.collider.gameObject.TryGetComponent<NavigationTile>(out neighborTiles[neighborsCount]))
            {
                neighborsCount++;
            }
            
        }
    }
}
