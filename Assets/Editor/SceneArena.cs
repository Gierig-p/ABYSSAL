using UnityEditor;
using UnityEngine;

namespace Abyssal.EditorTools
{
    /// <summary>Arena de testes: compartimento de submarino com todos os sistemas de combate.</summary>
    public static class SceneArena
    {
        [MenuItem("Abyssal/4. Montar arena de testes")]
        public static void Build()
        {
            var k = new LevelKit("TestArena", new Color(.045f, .105f, .125f), .021f, new Color(.33f, .39f, .405f));
            var hallS = new Style { wall = "wall_panel", low = "wall_rust", floor = "floor_plate", wet = true };
            var deco = new Style { wall = "wall_deco", floor = "floor_check", ceil = "ceiling", trim = "brass", pipes = false };
            var hall = k.R("Convés", -8f, 0f, 8f, 23f, hallS, 0f, 5.2f);
            var obs = k.R("Observatório", -17.4f, 5f, -8.4f, 17f, deco, 0f, 4f);
            var eng = k.R("Casa de bombas", 8.4f, 5f, 15f, 19f, new Style { wall = "wall_rust", low = "wall_concrete", floor = "floor_concrete" }, 0f, 3.6f);
            var aft = k.R("Antecâmara", -3f, 23.4f, 5f, 30f, new Style { wall = "wall_tile", low = "wall_tile", floor = "floor_concrete", split = 1.4f }, 0f, 3.4f);
            k.Lm.sandbox = true; k.Lm.fullArsenal = true; k.Lm.levelIndex = 0; k.Lm.levelTitle = "ARENA DE TESTES"; k.Goal("fim", "Elimine tudo o que se mover"); k.Start(0f, 2f, 0f);

            k.Arch(hall, obs, 8.5f, 2.6f, 2.8f); k.Arch(hall, obs, 14f, 2.6f, 2.8f); k.Door(hall, eng, 7.5f); k.Door(hall, eng, 15.5f, "", "", true); k.Door(hall, aft, 1f);
            k.Window(obs, Side.W, 8f, 4.6f, 2.7f, .55f); k.Window(obs, Side.W, 14f, 4.6f, 2.7f, .55f); k.Window(obs, Side.N, -13f, 5f, 2.4f, .7f);

            // Mezanino com escadas nos dois lados.
            k.Platform(hall, -8f, 18f, 8f, 23f, 2.5f); k.Platform(hall, 5.2f, 11f, 8f, 18f, 2.5f); foreach (float x in new[] { -5f, 0f, 5.1f }) k.Pillar(hall, x, 18.15f, 2.3f); k.Pillar(hall, 5.35f, 11.2f, 2.3f);
            float L = k.Stairs(hall, -6.8f, 14.2f, 0f, 1.7f, 0f, 2.5f); k.Rail(hall, -5.8f, 18.1f, 5.2f, 18.1f, 2.5f); k.Rail(hall, 5.3f, 18f, 5.3f, 11.1f, 2.5f); k.Rail(hall, 5.3f, 11.1f, 8f, 11.1f, 2.5f);
            k.Water(5.4f, 1f, 7.8f, 6f, .07f, .3f);

            k.P("crate_metal", -3.6f, 7.2f, 12f); k.P("crate", 3.4f, 7f, -14f); k.P("crate_small", 3.5f, 7f, 20f, .9f); k.P("barrel", 4.3f, 7.7f); k.P("crate_metal", 3.3f, 12.6f, 84f); k.P("crate", -4f, 12.4f, 30f); k.P("barrel", -4.9f, 11.8f); k.P("barrel", -7.3f, 3.2f); k.P("barrel", -7.2f, 4.1f, 40f); k.P("locker", -7.6f, 1.2f, 90f); k.P("locker_open", -7.6f, 1.8f, 90f); k.P("locker", -7.6f, 2.4f, 90f);
            k.P("console", 6.9f, 21.8f, 180f, 2.5f); k.P("monitor_wall", 2.6f, 22.7f, 180f, 2.5f); k.P("pump", -6f, 21.2f, 180f, 0f); k.P("generator", 11.8f, 12f, 90f, 0f, .82f); k.P("boiler", 13.8f, 17.4f, 200f, 0f, .92f); k.P("pump", 9.2f, 18.2f, 180f); k.P("toolbox", 9.3f, 6f, 30f); k.P("fuse_box", 0f, 0f, 0f, 1.4f, .001f, false);
            k.W(hall, Side.S, "fuse_box", 2.6f, 1.15f); k.W(hall, Side.S, "extinguisher", -2.4f, .7f, .12f); k.W(hall, Side.E, "valve", 3.4f, 1.4f, .12f); k.W(hall, Side.E, "pipe_v", 9.6f, 0f, .16f); k.W(hall, Side.W, "pipe_v", 4.9f, 0f, .16f); k.W(hall, Side.N, "vent_cover", -3f, 4.1f);
            k.Loose("crate_small", -2.6f, 9.6f, .05f, 8f, 25f); k.Loose("bucket", 2.2f, 9.8f, .05f, 2f); k.Loose("can", 3.2f, 7.4f, 1.5f, .4f); k.Loose("bottle", 3.8f, 6.8f, 1.5f, .5f); k.Loose("chair", -9.8f, 11.2f, .05f, 5f, 130f); k.Loose("stool", -14.5f, 6.4f, .05f, 3f);
            k.Bomb(-7.2f, 5f); k.Bomb(-1.6f, 17f); k.Bomb(2.6f, 11.4f); k.Bomb(-10.6f, 12.4f);
            k.Breakable("crate", 6.6f, 9.4f, 10f, 0f, k.Item(ItemKind.RevolverAmmo, 6.6f, 9.4f).gameObject);

            k.P("statue", -12.9f, 11f, 90f, 0f, .72f); k.P("desk", -10f, 15.9f, 180f); k.P("shelf", -9f, 11.2f, 270f); k.P("lab_tank", -15.6f, 15.9f, 150f, 0f, .95f); k.P("lab_tank_broken", -10.2f, 6.2f, 0f, 0f, .95f); k.P("mess_table", 0f, 27.5f, 90f); k.P("corpse_sit", -2.4f, 28.6f, 110f); k.P("op_table", 3.7f, 28.4f); k.P("iv_stand", 4.5f, 27.2f);
            k.P("corpse_back", -5.9f, 9.4f, 70f, .14f); k.Stain("pool", -5.9f, 9.5f, 2.2f); k.Stain("blood", -4.4f, 5f, 1.6f); k.Stain("blood", 1.4f, 12f, 1.3f); k.WallStain(hall, Side.W, 6.2f, 1.4f, 1.7f); k.Stain("scorch", 2.8f, 4f, 1.8f); k.P("papers", -10.6f, 14.8f, 40f, .012f); k.P("debris", 7f, 14f, 60f); k.P("column", -16.7f, 11f, 0f, 0f, 1.1f);

            k.Sign(hall, Side.N, "sign_setor01", 1f, 4.5f, 2.6f); k.Sign(hall, Side.W, "wall_respiram", 11.4f, 2.1f, 2.6f); k.Sign(hall, Side.E, "warn_agua", 4.8f, 2.3f, 1.3f); k.Sign(hall, Side.S, "wall_cabeca", 4.9f, 2f, 1.9f); k.Sign(hall, Side.S, "poster_mergulho", -4.6f, 1.75f, .8f); k.Sign(hall, Side.S, "poster_evolua", -5.7f, 1.7f, .8f); k.Sign(obs, Side.S, "poster_oceano", -12f, 1.9f, .95f); k.Sign(obs, Side.S, "poster_ciencia", -15f, 1.9f, .95f); k.Sign(aft, Side.W, "wall_doze", 26.6f, 1.9f, 1.9f); k.Sign(eng, Side.S, "warn_tensao", 13.6f, 2.2f, 1.2f);

            k.Lamp("lamp_dome", 0f, 4.5f, LevelKit.Warm, 1f); k.Lamp("lamp_dome", -1f, 12f, LevelKit.Warm, .95f, FlickerLight.Mode.Faulty); k.Lamp("lamp_tube", 5f, 14.6f, LevelKit.Cold, .5f, FlickerLight.Mode.Steady, false, 90f); k.Lamp("lamp_tube", 0f, 20.6f, LevelKit.Cold, .62f);
            k.Lamp("lamp_dome", -13f, 8f, LevelKit.Teal, .7f); k.Lamp("lamp_dome", -13f, 14.6f, LevelKit.Warm, .7f, FlickerLight.Mode.Steady, false); k.Lamp("lamp_tube", 10f, 8.6f, LevelKit.Amber, .8f, FlickerLight.Mode.Faulty); k.Lamp("lamp_dome", 10.4f, 16.6f, LevelKit.Amber, .8f); k.Lamp("op_lamp", 3.4f, 28f, LevelKit.Cold, .9f); k.WallLamp(hall, Side.W, 7.1f, LevelKit.Warm); k.WallLamp(hall, Side.W, 12.6f, LevelKit.Warm); k.WallLamp(hall, Side.E, 9.2f, LevelKit.Red, 1f, 1.9f, FlickerLight.Mode.Emergency); k.Beacon(hall, Side.S, 0f, 3.9f, LevelKit.Red, .45f);
            k.Hazard(HazardEmitter.Kind.Jet, new Vector3(7.7f, 2.3f, 2f), new Vector3(-1f, -.35f, 0f), 1f, .55f, "leak"); k.Hazard(HazardEmitter.Kind.Drip, new Vector3(6.4f, 5f, 4f), Vector3.down); k.Hazard(HazardEmitter.Kind.Steam, new Vector3(-5.2f, 3.5f, 21f), new Vector3(1f, -.4f, -.2f), 1f, .8f, "steam"); k.Hazard(HazardEmitter.Kind.Sparks, new Vector3(2.6f, 2.2f, .3f), Vector3.forward, .7f); k.Hazard(HazardEmitter.Kind.Fire, new Vector3(3f, .05f, 3.4f), Vector3.up, 1f, 1f, "fire"); k.Glow(3f, .8f, 3.4f, LevelKit.Amber, 2.2f, 5f); k.Hazard(HazardEmitter.Kind.Dust, Vector3.zero, Vector3.up);
            k.Bed("amb_deep", .8f); k.Loop("generator", 11.8f, 1.5f, 12f, .8f); k.Reverb(hall, AudioReverbPreset.Hangar); k.Reverb(obs, AudioReverbPreset.Hallway);

            k.Ocean(-52f, 11f, 72f, 90f, -5f, 3); k.Glow(-23f, 3f, 8f, LevelKit.Teal, 24f, 20f); k.Glow(-25f, 2f, 18f, LevelKit.Teal, 24f, 20f); k.Creature("whale", new Vector3(-46f, 7f, -44f), new Vector3(-38f, 9f, 70f), 34f, .62f, 5f); k.Creature("angler", new Vector3(-26f, 2f, 48f), new Vector3(-28f, 1f, -26f), 30f, .8f, 8f);

            k.Item(ItemKind.Medkit, -7f, 6f); k.Item(ItemKind.ManaPotion, -9.6f, 13f); k.Item(ItemKind.ShotgunAmmo, 7f, 16f, 2.5f); k.Item(ItemKind.RevolverAmmo, 3.6f, 25f);
            var z = k.Zone("arena", "CONVÉS DE TREINO", -8f, 7f, 8f, 23f); var w = k.Wave(z); k.E(z, w, EnemyKind.Deformado, -2f, 16f); k.E(z, w, EnemyKind.Atirador, 3f, 20f, 180f, 2.5f); k.E(z, w, EnemyKind.Cao, 1f, 16.5f);
            w = k.Wave(z, 1); k.E(z, w, EnemyKind.Executor, 1f, 25.4f); k.E(z, w, EnemyKind.Atirador, 11.5f, 7.4f, 270f); k.E(z, w, EnemyKind.Deformado, -10f, 9f, 90f); w = k.Wave(z, 1); k.E(z, w, EnemyKind.Cao, 3.4f, 25.4f); k.E(z, w, EnemyKind.Cao, -10f, 13.6f, 90f); k.E(z, w, EnemyKind.Executor, 0f, 28.8f);

            k.Tour(0f, 1.5f, 0f, "conves"); k.Tour(-6.5f, 1.8f, 38f, "canto"); k.Tour(-9.6f, 11.6f, 262f, "observatorio"); k.Tour(5.6f, 20.4f, 205f, "mezanino", 2.5f); k.Tour(9.3f, 16f, 130f, "bombas"); k.Tour(1f, 24.2f, 0f, "antecamara");
            k.Finish();
        }
    }
}
