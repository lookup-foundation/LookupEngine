// Copyright (c) Lookup Foundation and Contributors
//
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
//
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Collections;
using LookupEngine.Abstractions.Decomposition;

namespace LookupEngine.Benchmarks.Benchmarks;

/// <summary>
///     Declares the described types of <see cref="DescriptorLookupBenchmark" /> and creates their descriptors by a <see cref="DescriptorMap" /> and by an equivalent <c>switch</c> expression.
/// </summary>
internal static class DescriptorLookupSamples
{
    public static DescriptorMap CreateSmallMap()
    {
        return DescriptorMap.Combine(CreateSystemMap(), new DescriptorMapBuilder()
            .Add<Sample001>(static value => new LookupDescriptor(value))
            .Add<Sample002>(static value => new LookupDescriptor(value))
            .Add<Sample003>(static value => new LookupDescriptor(value))
            .Add<Sample004>(static value => new LookupDescriptor(value))
            .Add<Sample005>(static value => new LookupDescriptor(value))
            .Add<Sample006>(static value => new LookupDescriptor(value))
            .Add<Sample007>(static value => new LookupDescriptor(value))
            .Add<Sample008>(static value => new LookupDescriptor(value))
            .Add<Sample009>(static value => new LookupDescriptor(value))
            .Add<Sample010>(static value => new LookupDescriptor(value))
            .Build());
    }

    public static DescriptorMap CreateLargeMap()
    {
        return DescriptorMap.Combine(CreateSystemMap(), new DescriptorMapBuilder()
            .Add<Sample001>(static value => new LookupDescriptor(value))
            .Add<Sample002>(static value => new LookupDescriptor(value))
            .Add<Sample003>(static value => new LookupDescriptor(value))
            .Add<Sample004>(static value => new LookupDescriptor(value))
            .Add<Sample005>(static value => new LookupDescriptor(value))
            .Add<Sample006>(static value => new LookupDescriptor(value))
            .Add<Sample007>(static value => new LookupDescriptor(value))
            .Add<Sample008>(static value => new LookupDescriptor(value))
            .Add<Sample009>(static value => new LookupDescriptor(value))
            .Add<Sample010>(static value => new LookupDescriptor(value))
            .Add<Sample011>(static value => new LookupDescriptor(value))
            .Add<Sample012>(static value => new LookupDescriptor(value))
            .Add<Sample013>(static value => new LookupDescriptor(value))
            .Add<Sample014>(static value => new LookupDescriptor(value))
            .Add<Sample015>(static value => new LookupDescriptor(value))
            .Add<Sample016>(static value => new LookupDescriptor(value))
            .Add<Sample017>(static value => new LookupDescriptor(value))
            .Add<Sample018>(static value => new LookupDescriptor(value))
            .Add<Sample019>(static value => new LookupDescriptor(value))
            .Add<Sample020>(static value => new LookupDescriptor(value))
            .Add<Sample021>(static value => new LookupDescriptor(value))
            .Add<Sample022>(static value => new LookupDescriptor(value))
            .Add<Sample023>(static value => new LookupDescriptor(value))
            .Add<Sample024>(static value => new LookupDescriptor(value))
            .Add<Sample025>(static value => new LookupDescriptor(value))
            .Add<Sample026>(static value => new LookupDescriptor(value))
            .Add<Sample027>(static value => new LookupDescriptor(value))
            .Add<Sample028>(static value => new LookupDescriptor(value))
            .Add<Sample029>(static value => new LookupDescriptor(value))
            .Add<Sample030>(static value => new LookupDescriptor(value))
            .Add<Sample031>(static value => new LookupDescriptor(value))
            .Add<Sample032>(static value => new LookupDescriptor(value))
            .Add<Sample033>(static value => new LookupDescriptor(value))
            .Add<Sample034>(static value => new LookupDescriptor(value))
            .Add<Sample035>(static value => new LookupDescriptor(value))
            .Add<Sample036>(static value => new LookupDescriptor(value))
            .Add<Sample037>(static value => new LookupDescriptor(value))
            .Add<Sample038>(static value => new LookupDescriptor(value))
            .Add<Sample039>(static value => new LookupDescriptor(value))
            .Add<Sample040>(static value => new LookupDescriptor(value))
            .Add<Sample041>(static value => new LookupDescriptor(value))
            .Add<Sample042>(static value => new LookupDescriptor(value))
            .Add<Sample043>(static value => new LookupDescriptor(value))
            .Add<Sample044>(static value => new LookupDescriptor(value))
            .Add<Sample045>(static value => new LookupDescriptor(value))
            .Add<Sample046>(static value => new LookupDescriptor(value))
            .Add<Sample047>(static value => new LookupDescriptor(value))
            .Add<Sample048>(static value => new LookupDescriptor(value))
            .Add<Sample049>(static value => new LookupDescriptor(value))
            .Add<Sample050>(static value => new LookupDescriptor(value))
            .Add<Sample051>(static value => new LookupDescriptor(value))
            .Add<Sample052>(static value => new LookupDescriptor(value))
            .Add<Sample053>(static value => new LookupDescriptor(value))
            .Add<Sample054>(static value => new LookupDescriptor(value))
            .Add<Sample055>(static value => new LookupDescriptor(value))
            .Add<Sample056>(static value => new LookupDescriptor(value))
            .Add<Sample057>(static value => new LookupDescriptor(value))
            .Add<Sample058>(static value => new LookupDescriptor(value))
            .Add<Sample059>(static value => new LookupDescriptor(value))
            .Add<Sample060>(static value => new LookupDescriptor(value))
            .Add<Sample061>(static value => new LookupDescriptor(value))
            .Add<Sample062>(static value => new LookupDescriptor(value))
            .Add<Sample063>(static value => new LookupDescriptor(value))
            .Add<Sample064>(static value => new LookupDescriptor(value))
            .Add<Sample065>(static value => new LookupDescriptor(value))
            .Add<Sample066>(static value => new LookupDescriptor(value))
            .Add<Sample067>(static value => new LookupDescriptor(value))
            .Add<Sample068>(static value => new LookupDescriptor(value))
            .Add<Sample069>(static value => new LookupDescriptor(value))
            .Add<Sample070>(static value => new LookupDescriptor(value))
            .Add<Sample071>(static value => new LookupDescriptor(value))
            .Add<Sample072>(static value => new LookupDescriptor(value))
            .Add<Sample073>(static value => new LookupDescriptor(value))
            .Add<Sample074>(static value => new LookupDescriptor(value))
            .Add<Sample075>(static value => new LookupDescriptor(value))
            .Add<Sample076>(static value => new LookupDescriptor(value))
            .Add<Sample077>(static value => new LookupDescriptor(value))
            .Add<Sample078>(static value => new LookupDescriptor(value))
            .Add<Sample079>(static value => new LookupDescriptor(value))
            .Add<Sample080>(static value => new LookupDescriptor(value))
            .Add<Sample081>(static value => new LookupDescriptor(value))
            .Add<Sample082>(static value => new LookupDescriptor(value))
            .Add<Sample083>(static value => new LookupDescriptor(value))
            .Add<Sample084>(static value => new LookupDescriptor(value))
            .Add<Sample085>(static value => new LookupDescriptor(value))
            .Add<Sample086>(static value => new LookupDescriptor(value))
            .Add<Sample087>(static value => new LookupDescriptor(value))
            .Add<Sample088>(static value => new LookupDescriptor(value))
            .Add<Sample089>(static value => new LookupDescriptor(value))
            .Add<Sample090>(static value => new LookupDescriptor(value))
            .Add<Sample091>(static value => new LookupDescriptor(value))
            .Add<Sample092>(static value => new LookupDescriptor(value))
            .Add<Sample093>(static value => new LookupDescriptor(value))
            .Add<Sample094>(static value => new LookupDescriptor(value))
            .Add<Sample095>(static value => new LookupDescriptor(value))
            .Add<Sample096>(static value => new LookupDescriptor(value))
            .Add<Sample097>(static value => new LookupDescriptor(value))
            .Add<Sample098>(static value => new LookupDescriptor(value))
            .Add<Sample099>(static value => new LookupDescriptor(value))
            .Add<Sample100>(static value => new LookupDescriptor(value))
            .Add<Sample101>(static value => new LookupDescriptor(value))
            .Add<Sample102>(static value => new LookupDescriptor(value))
            .Add<Sample103>(static value => new LookupDescriptor(value))
            .Add<Sample104>(static value => new LookupDescriptor(value))
            .Add<Sample105>(static value => new LookupDescriptor(value))
            .Add<Sample106>(static value => new LookupDescriptor(value))
            .Add<Sample107>(static value => new LookupDescriptor(value))
            .Add<Sample108>(static value => new LookupDescriptor(value))
            .Add<Sample109>(static value => new LookupDescriptor(value))
            .Add<Sample110>(static value => new LookupDescriptor(value))
            .Add<Sample111>(static value => new LookupDescriptor(value))
            .Add<Sample112>(static value => new LookupDescriptor(value))
            .Add<Sample113>(static value => new LookupDescriptor(value))
            .Add<Sample114>(static value => new LookupDescriptor(value))
            .Add<Sample115>(static value => new LookupDescriptor(value))
            .Add<Sample116>(static value => new LookupDescriptor(value))
            .Add<Sample117>(static value => new LookupDescriptor(value))
            .Add<Sample118>(static value => new LookupDescriptor(value))
            .Add<Sample119>(static value => new LookupDescriptor(value))
            .Add<Sample120>(static value => new LookupDescriptor(value))
            .Build());
    }

    public static Descriptor SwitchSmall(object? obj, Type? type)
    {
        return obj switch
        {
            bool value when type is null || type == typeof(bool) => new LookupDescriptor(value),
            string value when type is null || type == typeof(string) => new LookupDescriptor(value),
            IEnumerable value => new LookupDescriptor(value),
            Exception value when type is null || type == typeof(Exception) => new LookupDescriptor(value),
            Sample001 value when type is null || type == typeof(Sample001) => new LookupDescriptor(value),
            Sample002 value when type is null || type == typeof(Sample002) => new LookupDescriptor(value),
            Sample003 value when type is null || type == typeof(Sample003) => new LookupDescriptor(value),
            Sample004 value when type is null || type == typeof(Sample004) => new LookupDescriptor(value),
            Sample005 value when type is null || type == typeof(Sample005) => new LookupDescriptor(value),
            Sample006 value when type is null || type == typeof(Sample006) => new LookupDescriptor(value),
            Sample007 value when type is null || type == typeof(Sample007) => new LookupDescriptor(value),
            Sample008 value when type is null || type == typeof(Sample008) => new LookupDescriptor(value),
            Sample009 value when type is null || type == typeof(Sample009) => new LookupDescriptor(value),
            Sample010 value when type is null || type == typeof(Sample010) => new LookupDescriptor(value),
            _ => new LookupDescriptor(obj)
        };
    }

    public static Descriptor SwitchLarge(object? obj, Type? type)
    {
        return obj switch
        {
            bool value when type is null || type == typeof(bool) => new LookupDescriptor(value),
            string value when type is null || type == typeof(string) => new LookupDescriptor(value),
            IEnumerable value => new LookupDescriptor(value),
            Exception value when type is null || type == typeof(Exception) => new LookupDescriptor(value),
            Sample001 value when type is null || type == typeof(Sample001) => new LookupDescriptor(value),
            Sample002 value when type is null || type == typeof(Sample002) => new LookupDescriptor(value),
            Sample003 value when type is null || type == typeof(Sample003) => new LookupDescriptor(value),
            Sample004 value when type is null || type == typeof(Sample004) => new LookupDescriptor(value),
            Sample005 value when type is null || type == typeof(Sample005) => new LookupDescriptor(value),
            Sample006 value when type is null || type == typeof(Sample006) => new LookupDescriptor(value),
            Sample007 value when type is null || type == typeof(Sample007) => new LookupDescriptor(value),
            Sample008 value when type is null || type == typeof(Sample008) => new LookupDescriptor(value),
            Sample009 value when type is null || type == typeof(Sample009) => new LookupDescriptor(value),
            Sample010 value when type is null || type == typeof(Sample010) => new LookupDescriptor(value),
            Sample011 value when type is null || type == typeof(Sample011) => new LookupDescriptor(value),
            Sample012 value when type is null || type == typeof(Sample012) => new LookupDescriptor(value),
            Sample013 value when type is null || type == typeof(Sample013) => new LookupDescriptor(value),
            Sample014 value when type is null || type == typeof(Sample014) => new LookupDescriptor(value),
            Sample015 value when type is null || type == typeof(Sample015) => new LookupDescriptor(value),
            Sample016 value when type is null || type == typeof(Sample016) => new LookupDescriptor(value),
            Sample017 value when type is null || type == typeof(Sample017) => new LookupDescriptor(value),
            Sample018 value when type is null || type == typeof(Sample018) => new LookupDescriptor(value),
            Sample019 value when type is null || type == typeof(Sample019) => new LookupDescriptor(value),
            Sample020 value when type is null || type == typeof(Sample020) => new LookupDescriptor(value),
            Sample021 value when type is null || type == typeof(Sample021) => new LookupDescriptor(value),
            Sample022 value when type is null || type == typeof(Sample022) => new LookupDescriptor(value),
            Sample023 value when type is null || type == typeof(Sample023) => new LookupDescriptor(value),
            Sample024 value when type is null || type == typeof(Sample024) => new LookupDescriptor(value),
            Sample025 value when type is null || type == typeof(Sample025) => new LookupDescriptor(value),
            Sample026 value when type is null || type == typeof(Sample026) => new LookupDescriptor(value),
            Sample027 value when type is null || type == typeof(Sample027) => new LookupDescriptor(value),
            Sample028 value when type is null || type == typeof(Sample028) => new LookupDescriptor(value),
            Sample029 value when type is null || type == typeof(Sample029) => new LookupDescriptor(value),
            Sample030 value when type is null || type == typeof(Sample030) => new LookupDescriptor(value),
            Sample031 value when type is null || type == typeof(Sample031) => new LookupDescriptor(value),
            Sample032 value when type is null || type == typeof(Sample032) => new LookupDescriptor(value),
            Sample033 value when type is null || type == typeof(Sample033) => new LookupDescriptor(value),
            Sample034 value when type is null || type == typeof(Sample034) => new LookupDescriptor(value),
            Sample035 value when type is null || type == typeof(Sample035) => new LookupDescriptor(value),
            Sample036 value when type is null || type == typeof(Sample036) => new LookupDescriptor(value),
            Sample037 value when type is null || type == typeof(Sample037) => new LookupDescriptor(value),
            Sample038 value when type is null || type == typeof(Sample038) => new LookupDescriptor(value),
            Sample039 value when type is null || type == typeof(Sample039) => new LookupDescriptor(value),
            Sample040 value when type is null || type == typeof(Sample040) => new LookupDescriptor(value),
            Sample041 value when type is null || type == typeof(Sample041) => new LookupDescriptor(value),
            Sample042 value when type is null || type == typeof(Sample042) => new LookupDescriptor(value),
            Sample043 value when type is null || type == typeof(Sample043) => new LookupDescriptor(value),
            Sample044 value when type is null || type == typeof(Sample044) => new LookupDescriptor(value),
            Sample045 value when type is null || type == typeof(Sample045) => new LookupDescriptor(value),
            Sample046 value when type is null || type == typeof(Sample046) => new LookupDescriptor(value),
            Sample047 value when type is null || type == typeof(Sample047) => new LookupDescriptor(value),
            Sample048 value when type is null || type == typeof(Sample048) => new LookupDescriptor(value),
            Sample049 value when type is null || type == typeof(Sample049) => new LookupDescriptor(value),
            Sample050 value when type is null || type == typeof(Sample050) => new LookupDescriptor(value),
            Sample051 value when type is null || type == typeof(Sample051) => new LookupDescriptor(value),
            Sample052 value when type is null || type == typeof(Sample052) => new LookupDescriptor(value),
            Sample053 value when type is null || type == typeof(Sample053) => new LookupDescriptor(value),
            Sample054 value when type is null || type == typeof(Sample054) => new LookupDescriptor(value),
            Sample055 value when type is null || type == typeof(Sample055) => new LookupDescriptor(value),
            Sample056 value when type is null || type == typeof(Sample056) => new LookupDescriptor(value),
            Sample057 value when type is null || type == typeof(Sample057) => new LookupDescriptor(value),
            Sample058 value when type is null || type == typeof(Sample058) => new LookupDescriptor(value),
            Sample059 value when type is null || type == typeof(Sample059) => new LookupDescriptor(value),
            Sample060 value when type is null || type == typeof(Sample060) => new LookupDescriptor(value),
            Sample061 value when type is null || type == typeof(Sample061) => new LookupDescriptor(value),
            Sample062 value when type is null || type == typeof(Sample062) => new LookupDescriptor(value),
            Sample063 value when type is null || type == typeof(Sample063) => new LookupDescriptor(value),
            Sample064 value when type is null || type == typeof(Sample064) => new LookupDescriptor(value),
            Sample065 value when type is null || type == typeof(Sample065) => new LookupDescriptor(value),
            Sample066 value when type is null || type == typeof(Sample066) => new LookupDescriptor(value),
            Sample067 value when type is null || type == typeof(Sample067) => new LookupDescriptor(value),
            Sample068 value when type is null || type == typeof(Sample068) => new LookupDescriptor(value),
            Sample069 value when type is null || type == typeof(Sample069) => new LookupDescriptor(value),
            Sample070 value when type is null || type == typeof(Sample070) => new LookupDescriptor(value),
            Sample071 value when type is null || type == typeof(Sample071) => new LookupDescriptor(value),
            Sample072 value when type is null || type == typeof(Sample072) => new LookupDescriptor(value),
            Sample073 value when type is null || type == typeof(Sample073) => new LookupDescriptor(value),
            Sample074 value when type is null || type == typeof(Sample074) => new LookupDescriptor(value),
            Sample075 value when type is null || type == typeof(Sample075) => new LookupDescriptor(value),
            Sample076 value when type is null || type == typeof(Sample076) => new LookupDescriptor(value),
            Sample077 value when type is null || type == typeof(Sample077) => new LookupDescriptor(value),
            Sample078 value when type is null || type == typeof(Sample078) => new LookupDescriptor(value),
            Sample079 value when type is null || type == typeof(Sample079) => new LookupDescriptor(value),
            Sample080 value when type is null || type == typeof(Sample080) => new LookupDescriptor(value),
            Sample081 value when type is null || type == typeof(Sample081) => new LookupDescriptor(value),
            Sample082 value when type is null || type == typeof(Sample082) => new LookupDescriptor(value),
            Sample083 value when type is null || type == typeof(Sample083) => new LookupDescriptor(value),
            Sample084 value when type is null || type == typeof(Sample084) => new LookupDescriptor(value),
            Sample085 value when type is null || type == typeof(Sample085) => new LookupDescriptor(value),
            Sample086 value when type is null || type == typeof(Sample086) => new LookupDescriptor(value),
            Sample087 value when type is null || type == typeof(Sample087) => new LookupDescriptor(value),
            Sample088 value when type is null || type == typeof(Sample088) => new LookupDescriptor(value),
            Sample089 value when type is null || type == typeof(Sample089) => new LookupDescriptor(value),
            Sample090 value when type is null || type == typeof(Sample090) => new LookupDescriptor(value),
            Sample091 value when type is null || type == typeof(Sample091) => new LookupDescriptor(value),
            Sample092 value when type is null || type == typeof(Sample092) => new LookupDescriptor(value),
            Sample093 value when type is null || type == typeof(Sample093) => new LookupDescriptor(value),
            Sample094 value when type is null || type == typeof(Sample094) => new LookupDescriptor(value),
            Sample095 value when type is null || type == typeof(Sample095) => new LookupDescriptor(value),
            Sample096 value when type is null || type == typeof(Sample096) => new LookupDescriptor(value),
            Sample097 value when type is null || type == typeof(Sample097) => new LookupDescriptor(value),
            Sample098 value when type is null || type == typeof(Sample098) => new LookupDescriptor(value),
            Sample099 value when type is null || type == typeof(Sample099) => new LookupDescriptor(value),
            Sample100 value when type is null || type == typeof(Sample100) => new LookupDescriptor(value),
            Sample101 value when type is null || type == typeof(Sample101) => new LookupDescriptor(value),
            Sample102 value when type is null || type == typeof(Sample102) => new LookupDescriptor(value),
            Sample103 value when type is null || type == typeof(Sample103) => new LookupDescriptor(value),
            Sample104 value when type is null || type == typeof(Sample104) => new LookupDescriptor(value),
            Sample105 value when type is null || type == typeof(Sample105) => new LookupDescriptor(value),
            Sample106 value when type is null || type == typeof(Sample106) => new LookupDescriptor(value),
            Sample107 value when type is null || type == typeof(Sample107) => new LookupDescriptor(value),
            Sample108 value when type is null || type == typeof(Sample108) => new LookupDescriptor(value),
            Sample109 value when type is null || type == typeof(Sample109) => new LookupDescriptor(value),
            Sample110 value when type is null || type == typeof(Sample110) => new LookupDescriptor(value),
            Sample111 value when type is null || type == typeof(Sample111) => new LookupDescriptor(value),
            Sample112 value when type is null || type == typeof(Sample112) => new LookupDescriptor(value),
            Sample113 value when type is null || type == typeof(Sample113) => new LookupDescriptor(value),
            Sample114 value when type is null || type == typeof(Sample114) => new LookupDescriptor(value),
            Sample115 value when type is null || type == typeof(Sample115) => new LookupDescriptor(value),
            Sample116 value when type is null || type == typeof(Sample116) => new LookupDescriptor(value),
            Sample117 value when type is null || type == typeof(Sample117) => new LookupDescriptor(value),
            Sample118 value when type is null || type == typeof(Sample118) => new LookupDescriptor(value),
            Sample119 value when type is null || type == typeof(Sample119) => new LookupDescriptor(value),
            Sample120 value when type is null || type == typeof(Sample120) => new LookupDescriptor(value),
            _ => new LookupDescriptor(obj)
        };
    }

    private static DescriptorMap CreateSystemMap()
    {
        return new DescriptorMapBuilder()
            .Add<bool>(static value => new LookupDescriptor(value))
            .Add<string>(static value => new LookupDescriptor(value))
            .Add<IEnumerable>(static value => new LookupDescriptor(value))
            .Add<Exception>(static value => new LookupDescriptor(value))
            .Add<object?>(static value => new LookupDescriptor(value))
            .Build();
    }
}

internal sealed class LookupDescriptor(object? value) : Descriptor
{
    public object? Value { get; } = value;
}

// The switch expression checks an open class slower than a sealed one, and most described types of an application are open.
// ReSharper disable ClassCanBeSealed.Global
internal class SampleBase;

internal sealed class UnknownSample : SampleBase;

internal sealed class DerivedSample : Sample010;

internal sealed class SampleCollection : Sample005, IEnumerable
{
    public IEnumerator GetEnumerator()
    {
        return Array.Empty<object>().GetEnumerator();
    }
}

internal class Sample001 : SampleBase;

internal class Sample002 : SampleBase;

internal class Sample003 : SampleBase;

internal class Sample004 : SampleBase;

internal class Sample005 : SampleBase;

internal class Sample006 : SampleBase;

internal class Sample007 : SampleBase;

internal class Sample008 : SampleBase;

internal class Sample009 : SampleBase;

internal class Sample010 : SampleBase;

internal class Sample011 : SampleBase;

internal class Sample012 : SampleBase;

internal class Sample013 : SampleBase;

internal class Sample014 : SampleBase;

internal class Sample015 : SampleBase;

internal class Sample016 : SampleBase;

internal class Sample017 : SampleBase;

internal class Sample018 : SampleBase;

internal class Sample019 : SampleBase;

internal class Sample020 : SampleBase;

internal class Sample021 : SampleBase;

internal class Sample022 : SampleBase;

internal class Sample023 : SampleBase;

internal class Sample024 : SampleBase;

internal class Sample025 : SampleBase;

internal class Sample026 : SampleBase;

internal class Sample027 : SampleBase;

internal class Sample028 : SampleBase;

internal class Sample029 : SampleBase;

internal class Sample030 : SampleBase;

internal class Sample031 : SampleBase;

internal class Sample032 : SampleBase;

internal class Sample033 : SampleBase;

internal class Sample034 : SampleBase;

internal class Sample035 : SampleBase;

internal class Sample036 : SampleBase;

internal class Sample037 : SampleBase;

internal class Sample038 : SampleBase;

internal class Sample039 : SampleBase;

internal class Sample040 : SampleBase;

internal class Sample041 : SampleBase;

internal class Sample042 : SampleBase;

internal class Sample043 : SampleBase;

internal class Sample044 : SampleBase;

internal class Sample045 : SampleBase;

internal class Sample046 : SampleBase;

internal class Sample047 : SampleBase;

internal class Sample048 : SampleBase;

internal class Sample049 : SampleBase;

internal class Sample050 : SampleBase;

internal class Sample051 : SampleBase;

internal class Sample052 : SampleBase;

internal class Sample053 : SampleBase;

internal class Sample054 : SampleBase;

internal class Sample055 : SampleBase;

internal class Sample056 : SampleBase;

internal class Sample057 : SampleBase;

internal class Sample058 : SampleBase;

internal class Sample059 : SampleBase;

internal class Sample060 : SampleBase;

internal class Sample061 : SampleBase;

internal class Sample062 : SampleBase;

internal class Sample063 : SampleBase;

internal class Sample064 : SampleBase;

internal class Sample065 : SampleBase;

internal class Sample066 : SampleBase;

internal class Sample067 : SampleBase;

internal class Sample068 : SampleBase;

internal class Sample069 : SampleBase;

internal class Sample070 : SampleBase;

internal class Sample071 : SampleBase;

internal class Sample072 : SampleBase;

internal class Sample073 : SampleBase;

internal class Sample074 : SampleBase;

internal class Sample075 : SampleBase;

internal class Sample076 : SampleBase;

internal class Sample077 : SampleBase;

internal class Sample078 : SampleBase;

internal class Sample079 : SampleBase;

internal class Sample080 : SampleBase;

internal class Sample081 : SampleBase;

internal class Sample082 : SampleBase;

internal class Sample083 : SampleBase;

internal class Sample084 : SampleBase;

internal class Sample085 : SampleBase;

internal class Sample086 : SampleBase;

internal class Sample087 : SampleBase;

internal class Sample088 : SampleBase;

internal class Sample089 : SampleBase;

internal class Sample090 : SampleBase;

internal class Sample091 : SampleBase;

internal class Sample092 : SampleBase;

internal class Sample093 : SampleBase;

internal class Sample094 : SampleBase;

internal class Sample095 : SampleBase;

internal class Sample096 : SampleBase;

internal class Sample097 : SampleBase;

internal class Sample098 : SampleBase;

internal class Sample099 : SampleBase;

internal class Sample100 : SampleBase;

internal class Sample101 : SampleBase;

internal class Sample102 : SampleBase;

internal class Sample103 : SampleBase;

internal class Sample104 : SampleBase;

internal class Sample105 : SampleBase;

internal class Sample106 : SampleBase;

internal class Sample107 : SampleBase;

internal class Sample108 : SampleBase;

internal class Sample109 : SampleBase;

internal class Sample110 : SampleBase;

internal class Sample111 : SampleBase;

internal class Sample112 : SampleBase;

internal class Sample113 : SampleBase;

internal class Sample114 : SampleBase;

internal class Sample115 : SampleBase;

internal class Sample116 : SampleBase;

internal class Sample117 : SampleBase;

internal class Sample118 : SampleBase;

internal class Sample119 : SampleBase;

internal class Sample120 : SampleBase;
