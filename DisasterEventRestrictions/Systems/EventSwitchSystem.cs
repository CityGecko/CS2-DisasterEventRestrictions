// Disaster & Event Restrictions for Cities: Skylines II
// Copyright (C) 2026 CityGecko
// Licensed under the GNU General Public License v3 or later. See LICENSE.

using System;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.City;
using Game.Common;
using Game.Events;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace DisasterEventRestrictions.Systems
{
    /// <summary>
    /// The game starts an event with the probability stored in its prefab: WeatherHazardSystem (WeatherPhenomenonData),
    /// FireHazardSystem (FireData) and RoadSafetySystem (TrafficAccidentData). Switched off = probability 0. The value is not part of the savegame. Game modes set it again when a city is
    /// loaded, therefore it is checked in every simulation step (one read each).
    /// </summary>
    public partial class EventSwitchSystem : GameSystemBase
    {
        private enum Kind
        {
            Weather,
            Fire,
            Accident,
        }

        private sealed class Disaster
        {
            public Kind m_Kind;

            /// <summary>Name of the event prefab in the game.</summary>
            public string m_PrefabName;
            public Func<Setting, bool> m_IsOn;
            public Entity m_Prefab;

            /// <summary>Probability of the game (or game mode) while it is switched off here.</summary>
            public float m_Probability;

            /// <summary>The probability was set to 0 here and has to be restored.</summary>
            public bool m_Blocked;

            /// <summary>Running disasters were ended since the city was loaded or the switch was turned off.</summary>
            public bool m_Ended;

            /// <summary>Own dice roll, see CountPrevented. Only for the log.</summary>
            public int m_Prevented;
        }

        /// <summary>Interval and time step of the game's WeatherHazardSystem.</summary>
        private const int kRollInterval = 2048;
        private const float kRollTimeDelta = 34.133335f;

        private readonly Disaster[] m_Disasters =
        {
            new Disaster { m_PrefabName = "Hail Storm", m_IsOn = s => s.HailStorms },
            new Disaster { m_PrefabName = "Lightning Strike", m_IsOn = s => s.Thunderstorms },
            new Disaster { m_PrefabName = "Tornado", m_IsOn = s => s.Tornadoes },
            new Disaster { m_PrefabName = "Forest Fire", m_IsOn = s => s.ForestFires, m_Kind = Kind.Fire },
            new Disaster { m_PrefabName = "Building Fire", m_IsOn = s => s.BuildingFires, m_Kind = Kind.Fire },
            new Disaster { m_PrefabName = "Lose Control Accident", m_IsOn = s => s.CarAccidents, m_Kind = Kind.Accident },
        };

        private PrefabSystem m_PrefabSystem;
        private SimulationSystem m_SimulationSystem;
        private ClimateSystem m_ClimateSystem;
        private CityConfigurationSystem m_CityConfigurationSystem;
        private int m_StepsSinceRoll;
        private EntityQuery m_PrefabQuery;
        private EntityQuery m_RunningQuery;
        private EntityQuery m_WarningQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_ClimateSystem = World.GetOrCreateSystemManaged<ClimateSystem>();
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            m_PrefabQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<EventData>() },
                Any = new[]
                {
                    ComponentType.ReadOnly<WeatherPhenomenonData>(),
                    ComponentType.ReadOnly<FireData>(),
                    ComponentType.ReadOnly<TrafficAccidentData>(),
                },
            });
            m_RunningQuery = GetEntityQuery(
                ComponentType.ReadOnly<Game.Events.WeatherPhenomenon>(),
                ComponentType.ReadOnly<PrefabRef>(),
                ComponentType.ReadWrite<Duration>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>());
            m_WarningQuery = GetEntityQuery(ComponentType.ReadWrite<Game.Buildings.EarlyDisasterWarningDuration>());
        }

        protected override void OnGameLoadingComplete(Purpose purpose, GameMode mode)
        {
            base.OnGameLoadingComplete(purpose, mode);
            FindPrefabs();
        }

        private void FindPrefabs()
        {
            using (NativeArray<Entity> prefabs = m_PrefabQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Disaster disaster in m_Disasters)
                {
                    Entity found = Entity.Null;
                    foreach (Entity prefab in prefabs)
                    {
                        if (m_PrefabSystem.GetPrefabName(prefab) == disaster.m_PrefabName && HasData(prefab, disaster.m_Kind))
                        {
                            found = prefab;
                            break;
                        }
                    }

                    if (found == Entity.Null)
                    {
                        Mod.log.Warn($"{disaster.m_PrefabName}: not found in the game, the switch has no effect");
                    }

                    if (found != disaster.m_Prefab)
                    {
                        disaster.m_Prefab = found;
                        disaster.m_Probability = 0f;
                        disaster.m_Blocked = false;
                    }

                    // A disaster saved with the city ends too.
                    disaster.m_Ended = false;
                    disaster.m_Prevented = 0;
                }
            }

            m_StepsSinceRoll = 0;
        }

        protected override void OnUpdate()
        {
            Setting settings = Mod.Settings;
            if (settings == null)
            {
                return;
            }

            bool roll = ++m_StepsSinceRoll >= kRollInterval;
            if (roll)
            {
                m_StepsSinceRoll = 0;
            }

            foreach (Disaster disaster in m_Disasters)
            {
                if (disaster.m_Prefab == Entity.Null || !HasData(disaster.m_Prefab, disaster.m_Kind))
                {
                    continue;
                }

                float probability = GetProbability(disaster);
                if (disaster.m_IsOn(settings))
                {
                    if (disaster.m_Blocked && probability == 0f)
                    {
                        SetProbability(disaster, disaster.m_Probability);
                        Mod.log.Info($"{disaster.m_PrefabName}: on, probability {disaster.m_Probability}");
                    }

                    disaster.m_Blocked = false;
                    disaster.m_Ended = false;
                    continue;
                }

                if (probability != 0f)
                {
                    disaster.m_Probability = probability;
                    disaster.m_Blocked = true;
                    SetProbability(disaster, 0f);
                    Mod.log.Info($"{disaster.m_PrefabName}: off, probability was {disaster.m_Probability}");
                }

                // Fires and accidents that are already there are left to the fire service and the police. They are not
                // counted either: the game rolls the dice for single buildings, trees and roads.
                if (disaster.m_Kind != Kind.Weather)
                {
                    continue;
                }

                if (!disaster.m_Ended)
                {
                    // Only once, so that a disaster started on purpose with another mod is left alone.
                    disaster.m_Ended = true;
                    EndRunning(disaster);
                }

                if (roll && disaster.m_Blocked)
                {
                    CountPrevented(disaster, EntityManager.GetComponentData<WeatherPhenomenonData>(disaster.m_Prefab));
                }
            }
        }

        private bool HasData(Entity prefab, Kind kind)
        {
            switch (kind)
            {
                case Kind.Fire: return EntityManager.HasComponent<FireData>(prefab);
                case Kind.Accident: return EntityManager.HasComponent<TrafficAccidentData>(prefab);
                default: return EntityManager.HasComponent<WeatherPhenomenonData>(prefab);
            }
        }

        private float GetProbability(Disaster disaster)
        {
            switch (disaster.m_Kind)
            {
                case Kind.Fire: return EntityManager.GetComponentData<FireData>(disaster.m_Prefab).m_StartProbability;
                case Kind.Accident: return EntityManager.GetComponentData<TrafficAccidentData>(disaster.m_Prefab).m_OccurenceProbability;
                default: return EntityManager.GetComponentData<WeatherPhenomenonData>(disaster.m_Prefab).m_OccurenceProbability;
            }
        }

        private void SetProbability(Disaster disaster, float probability)
        {
            switch (disaster.m_Kind)
            {
                case Kind.Fire:
                    FireData fire = EntityManager.GetComponentData<FireData>(disaster.m_Prefab);
                    fire.m_StartProbability = probability;
                    EntityManager.SetComponentData(disaster.m_Prefab, fire);
                    break;
                case Kind.Accident:
                    TrafficAccidentData accident = EntityManager.GetComponentData<TrafficAccidentData>(disaster.m_Prefab);
                    accident.m_OccurenceProbability = probability;
                    EntityManager.SetComponentData(disaster.m_Prefab, accident);
                    break;
                default:
                    WeatherPhenomenonData weather = EntityManager.GetComponentData<WeatherPhenomenonData>(disaster.m_Prefab);
                    weather.m_OccurenceProbability = probability;
                    EntityManager.SetComponentData(disaster.m_Prefab, weather);
                    break;
            }
        }

        /// <summary>
        /// Rolls the dice as WeatherHazardSystem would with the original probability, only for the log. It is an own
        /// roll: the number is right on average, it is not the very disaster the game would have started.
        /// </summary>
        private void CountPrevented(Disaster disaster, WeatherPhenomenonData data)
        {
            // As in the game: the city option only stops disasters that cause damage.
            if ((data.m_DamageSeverity != 0f && !m_CityConfigurationSystem.naturalDisasters)
                || (EntityManager.HasComponent<Locked>(disaster.m_Prefab) && EntityManager.IsComponentEnabled<Locked>(disaster.m_Prefab)))
            {
                return;
            }

            float temperature = m_ClimateSystem.temperature;
            float center = MathUtils.Center(data.m_OccurenceTemperature);
            float extents = math.max(0.5f, MathUtils.Extents(data.m_OccurenceTemperature));
            float offset = (temperature - center) / extents;
            float chance = disaster.m_Probability
                * math.max(0f, 1f - offset * offset)
                * RangeFactor(m_ClimateSystem.precipitation, data.m_OccurenceRain)
                * RangeFactor(m_ClimateSystem.cloudiness, data.m_OccurenceCloudiness)
                * kRollTimeDelta;

            Unity.Mathematics.Random random = RandomSeed.Next().GetRandom(disaster.m_Prefab.Index);
            int count = 0;
            while (random.NextFloat(100f) < chance)
            {
                count++;
                chance -= 100f;
            }

            if (count > 0)
            {
                disaster.m_Prevented += count;
                Mod.log.Info($"{disaster.m_PrefabName}: prevented {count} ({disaster.m_Prevented} since loading, estimated)");
            }
        }

        /// <summary>Factor for rain and clouds, same cases as in WeatherHazardSystem.</summary>
        private static float RangeFactor(float value, Bounds1 range)
        {
            float size = math.max(0.001f, range.max - range.min);
            if (range.min == 0f && range.max == 0f)
            {
                return 1f;
            }

            if (range.max > 0.999f)
            {
                return range.min >= 0.001f ? math.saturate((value - range.min) / size) : 1f;
            }

            return range.min < 0.001f ? math.saturate((range.max - value) / size) : 1f;
        }

        /// <summary>Sets the end to now. The game then removes the disaster itself and lets the citizens out of the shelters.</summary>
        private void EndRunning(Disaster disaster)
        {
            if (m_RunningQuery.IsEmptyIgnoreFilter)
            {
                return;
            }

            uint now = m_SimulationSystem.frameIndex;
            int ended = 0;
            using (NativeArray<Entity> events = m_RunningQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity entity in events)
                {
                    Duration duration = EntityManager.GetComponentData<Duration>(entity);
                    if (EntityManager.GetComponentData<PrefabRef>(entity).m_Prefab != disaster.m_Prefab || duration.m_EndFrame <= now)
                    {
                        continue;
                    }

                    EndWarning(duration.m_EndFrame, now);
                    duration.m_StartFrame = Math.Min(duration.m_StartFrame, now);
                    duration.m_EndFrame = now;
                    EntityManager.SetComponentData(entity, duration);
                    ended++;
                }
            }

            if (ended > 0)
            {
                Mod.log.Info($"{disaster.m_PrefabName}: {ended} running ended");
            }
        }

        /// <summary>The sirens of the early disaster warning have their own copy of the end.</summary>
        private void EndWarning(uint end, uint now)
        {
            using (NativeArray<Entity> buildings = m_WarningQuery.ToEntityArray(Allocator.Temp))
            {
                foreach (Entity building in buildings)
                {
                    var warning = EntityManager.GetComponentData<Game.Buildings.EarlyDisasterWarningDuration>(building);
                    if (warning.m_EndFrame == end)
                    {
                        warning.m_EndFrame = now;
                        EntityManager.SetComponentData(building, warning);
                    }
                }
            }
        }
    }
}
