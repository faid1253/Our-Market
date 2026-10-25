using UnityEngine;
using UnityEngine.SceneManagement; 

public class GameManager : MonoBehaviour
{
   
    void OnTriggerEnter(Collider other)
    {
      
        if (other.CompareTag("Obstacle"))
        {
            Debug.Log("Collision with Obstacle! Resetting game...");
            ResetGame(); 
        }
    }

  
    void ResetGame()
    {
        
        string currentSceneName = SceneManager.GetActiveScene().name;


        SceneManager.LoadScene(currentSceneName);
    }
}
