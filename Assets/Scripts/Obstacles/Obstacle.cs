using System.Collections.Generic;
using UnityEngine;

public class Obstacle : MonoBehaviour
{
    private readonly Dictionary<LimbHealth, int> limbContacts = new Dictionary<LimbHealth, int>();

    private void Awake()
    {
        foreach (Collider obstacleCollider in GetComponentsInChildren<Collider>())
        {
            obstacleCollider.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        LimbHealth limb = other.GetComponentInParent<LimbHealth>();
        if (limb == null)
        {
            return;
        }

        if (limbContacts.TryGetValue(limb, out int colliderContactCount))
        {
            limbContacts[limb] = colliderContactCount + 1;
            return;
        }

        limbContacts.Add(limb, 1);
        limb.GetComponent<LimbController>().PuppetRunner.RegisterLimbContact(limb);
    }

    private void OnTriggerExit(Collider other)
    {
        LimbHealth limb = other.GetComponentInParent<LimbHealth>();
        if (limb == null || !limbContacts.TryGetValue(limb, out int colliderContactCount))
        {
            return;
        }

        if (colliderContactCount <= 1)
        {
            limbContacts.Remove(limb);
            limb.GetComponent<LimbController>().PuppetRunner.UnregisterLimbContact(limb);
        }
        else
        {
            limbContacts[limb] = colliderContactCount - 1;
        }
    }

    private void OnDisable()
    {
        foreach (LimbHealth limb in limbContacts.Keys)
        {
            limb.GetComponent<LimbController>().PuppetRunner.UnregisterLimbContact(limb);
        }

        limbContacts.Clear();
    }
}

