using UnityEngine;

public class LevelFinish : MonoBehaviour
{
    public LevelManager levelManager;

    void Start()
    {
        levelManager = GameObject.Find("LevelManager").GetComponent<LevelManager>();
    }
    
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            Sfx.Play(Sfx.LevelFinish);
            levelManager.NextLevel();
        }
    }
}