using System.Collections.Generic;
using UnityEngine;

public class SimpleInventory : MonoBehaviour
{
    public static SimpleInventory Instance { get; private set; }

    private readonly HashSet<string> keys = new HashSet<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void AddKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId))
            return;

        keys.Add(keyId);
    }

    public bool HasKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId))
            return false;

        return keys.Contains(keyId);
    }

    public void RemoveKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId))
            return;

        keys.Remove(keyId);
    }
}