using UnityEngine; 

public class GridGenerator : MonoBehaviour
{

    public GameObject cubePrefab;

 
 
    public int width = 3;
    public int height = 5;
    
    public float spacing = 1.4f;

    void Start()
    {
       
        if (cubePrefab == null)
        {
            Debug.LogError("Cube Prefab is not assigned! Please assign a prefab in the Inspector.");
            return; 
        }

        GenerateGrid(); 
    }

   
    void GenerateGrid()
    {
    
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                
                Vector3 spawnPosition = new Vector3(x * spacing, 0f, z * spacing);

                GameObject newCube = Instantiate(cubePrefab, spawnPosition, Quaternion.identity);
                
                newCube.transform.parent = this.transform;
            }
        }

    }
}
