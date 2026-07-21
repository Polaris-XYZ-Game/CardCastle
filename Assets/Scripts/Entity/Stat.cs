using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Stat
{
    private float baseValue;
    private float minValue;

    private List<float> flatModifiers = new List<float>();
    private List<float> percentModifiers = new List<float>();

    public Stat(float baseValue, float minValue = float.NegativeInfinity)
    {
        this.baseValue = baseValue;
        this.minValue = minValue;
    }

    public float BaseValue => baseValue;

    public float Value
    {
        get
        {
            float finalValue = baseValue;

            foreach (float mod in flatModifiers)
                finalValue += mod;

            float percentSum = 0f;
            foreach (float mod in percentModifiers)
                percentSum += mod;

            finalValue *= (1 + percentSum);

            return Mathf.Max(minValue, finalValue);
        }
    }

    public void AddModifier(float value, bool isPercent = false)
    {
        if (isPercent) percentModifiers.Add(value);
        else flatModifiers.Add(value);
    }

    public void RemoveModifier(float value, bool isPercent = false)
    {
        if (isPercent) percentModifiers.Remove(value);
        else flatModifiers.Remove(value);
    }
}

public static class PlayerStatFormulas
{
    public const float MaxEvasionChance = 0.6f;
    public const float MinDrawCooldown = 0.1f;

    public static float GetPercentMultiplier(float statValue)
    {
        return 1f + statValue / 100f;
    }

    public static float CalculateIncomingDamage(float baseDamage, float defense)
    {
        if (baseDamage <= 0f) return 0f;

        float multiplier = defense >= 0f
            ? 20f / (defense + 20f)
            : 1f + (-defense / 20f);

        return Mathf.Max(1f, baseDamage * multiplier);
    }

    public static float CalculateEvasionChance(float evasion)
    {
        return CalculateEvasionChance(evasion, 0f);
    }

    public static float CalculateEvasionChance(float evasion, float capBonusPercentPoints)
    {
        float cap = MaxEvasionChance + Mathf.Max(0f, capBonusPercentPoints) / 100f;
        return Mathf.Min(Mathf.Max(0f, evasion) / 100f, cap);
    }

    public static float CalculateMoveSpeed(float baseMoveSpeed, float moveSpeed)
    {
        return Mathf.Max(0f, baseMoveSpeed * (1f + moveSpeed / 40f));
    }

    public static float CalculateHealthRegenPerSecond(float healthRegen)
    {
        return Mathf.Max(0f, healthRegen) / 10f;
    }

    public static float CalculateDamageMultiplier(float damageBonus)
    {
        return GetPercentMultiplier(damageBonus);
    }

    public static float CalculateDrawCooldown(float baseCooldown, float flowRate)
    {
        float safeBaseCooldown = Mathf.Max(0f, baseCooldown);
        float cooldown = flowRate >= 0f
            ? safeBaseCooldown * 40f / (flowRate + 40f)
            : safeBaseCooldown * (1f + (-flowRate / 40f));

        return Mathf.Max(MinDrawCooldown, cooldown);
    }

    public static float CalculatePickupRange(float basePickupRange, float pickupRange)
    {
        return Mathf.Max(0f, basePickupRange * GetPercentMultiplier(pickupRange));
    }

    public static int CalculatePrice(int basePrice, float priceDiscount)
    {
        return Mathf.Max(1, Mathf.RoundToInt(basePrice * (1f - priceDiscount / 100f)));
    }

    public static float CalculateLuckEfficiency(float luck)
    {
        return luck / (Mathf.Abs(luck) + 100f);
    }

    public static float GetStatValue(Stat stat)
    {
        return stat != null ? stat.Value : 0f;
    }
}
