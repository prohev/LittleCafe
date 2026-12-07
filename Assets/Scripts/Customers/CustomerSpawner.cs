using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns customers at the entrance and sends them to a free table.
/// This is a laid-back café: customers are patient, and later days only get a little busier.
/// </summary>
public class CustomerSpawner : MonoBehaviour
{
    [Header("Setup")]
    public CustomerController customerTemplate;
    public TableStation[] tables;
    public Vector3 spawnPoint = new Vector3(0f, -7f, 0f);
    public Vector3 doorPoint = new Vector3(0f, -4.2f, 0f);
    public Vector3 exitPoint = new Vector3(0f, -7f, 0f);

    [Header("Difficulty (day 1 values; later days scale from these)")]
    public float basePatience = 120f;     // seconds a customer waits for their food on day 1
    public float patienceLossPerDay = 5f;
    public float minPatience = 75f;
    public float baseSpawnDelay = 8f;

    int maxActiveCustomers = 3;
    float minSpawnDelay = 8f;
    float maxSpawnDelay = 13f;
    float customerPatience = 120f;

    readonly List<CustomerController> spawned = new List<CustomerController>();
    float timer;
    int customerCounter;
    bool stopped;

    /// <summary>How many customers are still in the café (walking in, waiting, eating or leaving).</summary>
    public int CustomersRemaining
    {
        get
        {
            spawned.RemoveAll(c => c == null);
            return spawned.Count;
        }
    }

    /// <summary>Closing time: nobody new comes in.</summary>
    public void StopSpawning()
    {
        stopped = true;
    }

    public void BeginDay(int day)
    {
        ClearAll();

        // Only tables that are switched on count (extra tables must be bought at the shop).
        int tableCount = 0;
        if (tables != null)
            foreach (TableStation t in tables)
                if (t != null && t.gameObject.activeInHierarchy) tableCount++;

        maxActiveCustomers = Mathf.Min(tableCount, 2 + day);          // day 1 = 3 customers at once
        minSpawnDelay = Mathf.Max(4f, baseSpawnDelay - 0.5f * (day - 1));
        maxSpawnDelay = minSpawnDelay + 5f;
        customerPatience = Mathf.Max(minPatience, basePatience - patienceLossPerDay * (day - 1));

        timer = 2f;
        customerCounter = 0;
        stopped = false;
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying || stopped) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            TrySpawn();
            timer = Random.Range(minSpawnDelay, maxSpawnDelay);
        }
    }

    void TrySpawn()
    {
        if (customerTemplate == null || tables == null || tables.Length == 0)
        {
            Debug.LogWarning("CustomerSpawner: missing customer template or tables.");
            return;
        }

        spawned.RemoveAll(c => c == null);
        int active = 0;
        List<TableStation> free = new List<TableStation>();
        foreach (TableStation t in tables)
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            if (t.State == TableState.Free) free.Add(t);
            else if (t.State != TableState.Dirty) active++;
        }
        if (active >= maxActiveCustomers || free.Count == 0) return;

        TableStation table = free[Random.Range(0, free.Count)];

        customerCounter++;
        GameObject obj = Instantiate(customerTemplate.gameObject, spawnPoint, Quaternion.identity);
        obj.name = "Customer " + customerCounter;
        obj.SetActive(true);

        CustomerController customer = obj.GetComponent<CustomerController>();
        table.Reserve(customer);
        customer.Init(table, doorPoint, exitPoint, customerCounter, customerPatience);
        spawned.Add(customer);
    }

    /// <summary>Removes every customer and frees the tables (day end, restart, menu).</summary>
    public void ClearAll()
    {
        foreach (CustomerController c in spawned)
            if (c != null) Destroy(c.gameObject);
        spawned.Clear();

        if (tables != null)
            foreach (TableStation t in tables)
                if (t != null) t.ResetStation();
    }
}
