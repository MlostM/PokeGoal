using UnityEngine;

// Wykrywa uderzenie wślizgu w przeciwnika
public class TackleDetector : MonoBehaviour
{
    private PlayerController owner;
    public bool isPlayerTeam;

    void Start()
    {
        owner = GetComponent<PlayerController>();
        isPlayerTeam = owner.isPlayerTeam;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Tylko gdy aktywnie wślizguję
        if (!owner.isTackling) return;

        PlayerController target = other.GetComponent<PlayerController>();
        if (target == null) return;

        // Uderzam tylko w przeciwników (inny team)
        if (target.isPlayerTeam == isPlayerTeam) return;

        // Zadaj obrażenia
        target.ReceiveTackle(owner.stats);
    }
}