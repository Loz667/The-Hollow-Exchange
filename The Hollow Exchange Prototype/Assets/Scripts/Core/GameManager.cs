using UnityEngine;

namespace HollowExchange.Core
{
    /// <summary>
    /// Thin bootstrap MonoBehaviour and, later, the composition root: it will build the services and
    /// pass them around. For now it only proves the scene wiring works.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        void Awake()
        {
            Debug.Log("[HollowExchange] GameManager booted. Run services arrive in later phases.");
        }
    }
}
