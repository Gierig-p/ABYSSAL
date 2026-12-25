using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Abyssal
{
    [Serializable]
    public class InventoryState
    {
        public float health = 100f, mana = 100f;
        public int medkits = 1, potions = 1;
        public int revolverMag = 6, revolverReserve = 24;
        public int shotgunMag, shotgunReserve;
        public bool hasShotgun, hasLevitate, hasFreeze, hasRifle;
        public int rifleMag, rifleReserve;
        public int weapon, ability;
    }

    [Serializable]
    public class RunStats
    {
        public float time;
        public int kills, headshots, shots, hits, powersUsed, secrets, deaths;
        public float damageTaken;
        public float Accuracy => shots > 0 ? Mathf.Clamp01(hits / (float)shots) : 0f;

        public void Add(RunStats o)
        {
            time += o.time; kills += o.kills; headshots += o.headshots; shots += o.shots; hits += o.hits;
            powersUsed += o.powersUsed; secrets += o.secrets; deaths += o.deaths; damageTaken += o.damageTaken;
        }
        public RunStats Clone() => (RunStats)MemberwiseClone();
    }

    [Serializable]
    public class SaveData
    {
        /// <summary>2 = inimigos posicionados desde o início, com identificadores fixos.</summary>
        public int version = 2;
        public int level = 1;
        public string checkpoint = "";
        /// <summary>Mortes seguidas no checkpoint atual; aumenta a ajuda na volta.</summary>
        public int deathsHere;
        public int objective;
        public int highestLevel = 1;
        public InventoryState inventory = new InventoryState();
        public InventoryState levelStart = new InventoryState();
        public RunStats levelStats = new RunStats();
        public RunStats previousStats = new RunStats();
        /// <summary>Identificadores persistentes: inimigos mortos, itens coletados, portas e interruptores usados.</summary>
        public List<string> consumed = new List<string>();
        public bool hasRun;
    }

    /// <summary>Salvamento local em JSON, com escrita atômica para não corromper o progresso.</summary>
    public static class SaveSystem
    {
        static string FilePath => AutoTestArgs.Active ? Path.Combine(Application.temporaryCachePath, "teste_" + System.Diagnostics.Process.GetCurrentProcess().Id + ".json") : Path.Combine(Application.persistentDataPath, "progresso.json");
        static SaveData cached;

        /// <summary>
        /// Na versão 1 os inimigos e itens tinham outros identificadores. O jogador recomeça o setor
        /// em que estava, mantendo armas, poderes e itens.
        /// </summary>
        public static SaveData Migrate(SaveData s)
        {
            if (s == null || s.version >= 2) return s;
            s.version = 2; s.checkpoint = ""; s.deathsHere = 0; s.objective = 0; s.consumed.Clear(); s.levelStats = new RunStats();
            // Compensa a volta: ninguém recomeça um setor ferido e sem recursos.
            var i = s.inventory; i.health = i.mana = 100f; i.medkits = Mathf.Max(i.medkits, 2); i.potions = Mathf.Max(i.potions, 2); i.revolverReserve = Mathf.Max(i.revolverReserve, 24);
            s.levelStart = JsonUtility.FromJson<InventoryState>(JsonUtility.ToJson(s.inventory));
            return s;
        }

        public static SaveData Current
        {
            get
            {
                if (cached != null) return cached;
                try { if (File.Exists(FilePath)) cached = Migrate(JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath))); }
                catch (Exception e) { Debug.LogWarning("Salvamento ilegível, iniciando novo: " + e.Message); }
                return cached ??= new SaveData();
            }
        }

        /// <summary>Carrega um salvamento a partir do texto (usado pelos testes).</summary>
        public static void LoadText(string json) => cached = Migrate(JsonUtility.FromJson<SaveData>(json));

        public static void Write()
        {
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Current, true));
                if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogError("Falha ao salvar: " + e.Message); }
        }

        public static void NewGame()
        {
            int highest = Current.highestLevel;
            cached = new SaveData { highestLevel = highest, hasRun = true };
            Write();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => cached = null;
    }
}
