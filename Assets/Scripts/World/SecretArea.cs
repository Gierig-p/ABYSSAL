using UnityEngine;

namespace Abyssal
{
    public class SecretArea : MonoBehaviour
    {
        public string id;
        void OnTriggerEnter(Collider c)
        {
            if (c.gameObject.layer != Layers.Player || LevelManager.I == null || LevelManager.I.IsConsumed(id)) return;
            LevelManager.I.Consume(id);
            AudioManager.PlayUI("secret"); GameEvents.RaiseNotify("ÁREA SECRETA ENCONTRADA"); GameEvents.RaiseSecret();
        }
    }
}
