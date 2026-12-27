#if UNITY_EDITOR
using System;
using Nemesis.Boxing;
using UnityEditor;

namespace Nemesis.Editor
{
    public static class ArcadeChecks
    {
        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Build()
        {
            Run();
            NemesisStandaloneBuild.BuildWindows();
        }

        [MenuItem("Nemesis/Test Arcade Memory")]
        public static void Run()
        {
            var meter = new PowerMeter();
            Check(!meter.Can(4,100) && !meter.Can(5,31), "Early special");
            for(int i=0;i<5;i++) meter.Hit();
            Check(meter.Can(4,100), "Heat readiness");
            meter.Spend(4);
            Check(!meter.Can(4,100) && meter.Can(5,30), "Heat cost and rage threshold");
            meter.Spend(5);
            Check(!meter.Can(5,12), "Duplicate rage");
            meter.Clear();
            Check(meter.Can(5,12) && !meter.Can(5,0) && meter.Heat==0, "Round reset");
            var specials=new ArcadeMemory();
            specials.Current.Record(4,0);
            specials.Current.Record(5,1);
            Check(specials.Chance(4)==0, "Special leaked");
            specials.Seal(17,"WIN");
            Check(specials.Chance(5)>0 && specials.History[0].Pairs[4,5]==1, "Special memory");
            var memory = new ArcadeMemory();
            for (int i = 0; i < 16; i++) memory.Current.Record(0, 0);
            Check(memory.Chance(0) == 0, "Round one leaked");
            memory.Seal(10, "WIN");
            Check(memory.Chance(0) > .9f && memory.Chance(2) == 0, "First adaptation");
            memory.Current.Record(0, 1);
            memory.Current.Record(2, 0);
            memory.Current.Record(3, 3);
            Check(memory.Chance(2) == 0, "Second round leaked");
            memory.Seal(21, "LOSS");
            Check(memory.Chance(0) > .92f && memory.Chance(2) > 0, "Cumulative learning");
            Check(memory.History[1].Whiffs == 1 && memory.History[1].Blocks[0] == 1, "Reporting");
            memory.Current.Record(0, 2);
            memory.Seal(32, "WIN");
            Check(memory.History[2].Slips[0] == 1 && memory.Completed == 3, "Final round");
            Check(new ArcadeMemory().Chance(0) == 0, "Fresh match");
            UnityEngine.Debug.Log("NEMESIS_ARCADE_MEMORY PASS");
        }
    }
}
#endif
