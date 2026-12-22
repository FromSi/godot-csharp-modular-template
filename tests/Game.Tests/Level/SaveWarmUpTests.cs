using Game.Game.Common.Service.JsonConverter;
using Game.Game.Level;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using NUnit.Framework;

namespace Game.Tests.Level;

// The warm-up prepares the JSON library only for the types its samples reach.
[TestFixture]
public class SaveWarmUpTests
{
    [Test]
    public void Samples_AreOneStateOfEverySlot()
    {
        Assert.That(SaveWarmUp.Samples().Select(sample => sample?.GetType()), Is.EqualTo(SaveCompatibilityTests.Slots));
    }

    // An empty list or a null would leave its item's type for the first real save.
    [Test]
    public void Samples_LeaveNoListEmptyAndNothingNull()
    {
        var gaps = new List<string>();

        foreach (var sample in SaveWarmUp.Samples())
        {
            Walk(sample!, sample!.GetType().Name, gaps);
        }

        Assert.That(gaps, Is.Empty);
    }

    [Test]
    public void Run_WritesAndReadsEverySample()
    {
        var converter = new JsonConverterStateService();

        foreach (var type in SaveCompatibilityTests.Slots)
        {
            converter.Register(type);
        }

        Assert.That(() => SaveWarmUp.Run(converter), Throws.Nothing);
        Assert.That(
            converter.Deserialize(converter.Serialize(SaveWarmUp.Samples())),
            Has.Count.EqualTo(SaveCompatibilityTests.Slots.Length)
        );
    }

    private static void Walk(object value, string path, List<string> gaps)
    {
        if (value is string or DateTime || value.GetType().IsPrimitive || value.GetType().IsEnum)
        {
            return;
        }

        if (value is IEnumerable items)
        {
            var list = (value is IDictionary dictionary ? dictionary.Values : items).Cast<object?>().ToList();

            if (list.Count == 0)
            {
                gaps.Add($"{path} is empty");
            }

            foreach (var item in list.Where(item => item != null))
            {
                Walk(item!, $"{path}[]", gaps);
            }

            return;
        }

        foreach (var property in Saved(value.GetType()))
        {
            var held = property.GetValue(value);

            if (held == null)
            {
                gaps.Add($"{path}.{property.Name} is null");
            }
            else
            {
                Walk(held, $"{path}.{property.Name}", gaps);
            }
        }
    }

    private static IEnumerable<PropertyInfo> Saved(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .Where(property => property.GetSetMethod() != null)
            .Where(property => property.GetCustomAttribute<JsonIgnoreAttribute>() == null);
    }
}
