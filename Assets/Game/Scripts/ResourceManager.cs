using System;
using UnityEngine;

public enum ResourceType
{
    Money, Soldier, Drone, Tank, Helicopter, WarShip, AntiAir,
    AirForce, GroundForce, NavalForce,
    Factory1, Factory2, Factory3, Factory4
}

[Serializable]
public class Resource
{
    public int Amount;
    public int Level = 1;
    public long Force;
    public int BaseOutput;
}

public class ResourceManager : MonoBehaviour
{
    [SerializeField] private UImanager uiManager;
    [SerializeField] private Resource[] resourcesMassive;

    public event Action Changed;
    public event Action BalanceChanged;
    public long ArmyStrength => GetForce(ResourceType.GroundForce) +
        GetForce(ResourceType.AirForce) + GetForce(ResourceType.NavalForce);
    public long IncomePerSecond { get; private set; }

    private void Awake()
    {
        Array.Resize(ref resourcesMassive, Enum.GetValues(typeof(ResourceType)).Length);
        for (int i = 0; i < resourcesMassive.Length; i++)
            resourcesMassive[i] ??= new Resource();
        uiManager.SetMoney(GetResource(ResourceType.Money));
        Refresh();
    }

    public int GetResource(ResourceType type) => resourcesMassive[(int)type].Amount;
    public int GetLevel(ResourceType type) => resourcesMassive[(int)type].Level;
    public long GetForce(ResourceType type) => resourcesMassive[(int)type].Force;

    public void AddResource(ResourceType type, long value)
    {
        var item = resourcesMassive[(int)type];
        item.Amount = (int)Math.Clamp(item.Amount + value, type == ResourceType.Money ? int.MinValue : 0, int.MaxValue);
        if (type == ResourceType.Money)
        {
            uiManager.SetMoney(item.Amount);
            BalanceChanged?.Invoke();
        }
        else Refresh();
    }

    public bool CanSpend(int cost) => cost > 0 && GetResource(ResourceType.Money) >= cost;

    public bool TrySpend(int cost)
    {
        if (!CanSpend(cost)) return false;
        AddResource(ResourceType.Money, -cost);
        return true;
    }

    public void AddLevel(ResourceType type, int value)
    {
        resourcesMassive[(int)type].Level = Math.Max(1, GetLevel(type) + value);
        Refresh();
    }

    public int LoseTroops()
    {
        int lost = 0;
        for (var type = ResourceType.Soldier; type <= ResourceType.AntiAir; type++)
        {
            var item = resourcesMassive[(int)type];
            int casualties = item.Amount / 5;
            if (UnityEngine.Random.Range(0, 5) < item.Amount % 5) casualties++;
            item.Amount -= casualties;
            lost += casualties;
        }
        Refresh();
        return lost;
    }

    private void Refresh()
    {
        // Unit strength and production are derived from ownership, never accumulated separately.
        long ground = 0, air = 0, navy = 0, income = 0;
        for (var type = ResourceType.Soldier; type <= ResourceType.Factory4; type++)
        {
            var item = resourcesMassive[(int)type];
            if (type >= ResourceType.AirForce && type <= ResourceType.NavalForce) continue;
            item.Force = item.Amount * OutputPerUnit(type);
            switch (type)
            {
                case ResourceType.Drone:
                case ResourceType.Helicopter: air += item.Force; break;
                case ResourceType.WarShip: navy += item.Force; break;
                case ResourceType.Soldier:
                case ResourceType.AntiAir:
                case ResourceType.Tank: ground += item.Force; break;
                default: income += item.Force; break;
            }
        }
        resourcesMassive[(int)ResourceType.GroundForce].Force = ground;
        resourcesMassive[(int)ResourceType.AirForce].Force = air;
        resourcesMassive[(int)ResourceType.NavalForce].Force = navy;
        IncomePerSecond = income;
        uiManager.Refresh(this);
        Changed?.Invoke();
    }

    public long OutputPerUnit(ResourceType type)
    {
        var item = resourcesMassive[(int)type];
        return (long)item.BaseOutput * item.Level;
    }
}
