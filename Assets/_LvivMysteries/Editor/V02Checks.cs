using System;
using System.IO;
using UnityEngine;
namespace LvivMysteries.Editor
{
    public static class V02Checks
    {
        static int checks;
        static void Check(bool condition,string message){if(!condition)throw new Exception("v0.2 check failed: "+message);checks++;}
        public static void Run()
        {
            checks=0;var prior=GameState.Current;string dir=Path.Combine(Path.GetTempPath(),"lviv-v02-checks-"+Guid.NewGuid());
            GameState.TestDirectory=dir;Directory.CreateDirectory(dir);
            try
            {
                Check(!GameState.Load(),"missing save");
                var v1=GameState.Decode("{\"saveVersion\":1,\"scene\":\"CoffeeMine\",\"x\":0,\"z\":15,\"fountainFound\":true,\"ledgerRead\":true}");
                Check(v1.saveVersion==3&&v1.roasterSolved&&v1.receiptFound,"mine migration opens stairs");
                Check(v1.FountainCount==1&&v1.discoveries.Contains("fountain.neptune"),"old fountain maps to Neptune");
                Check(v1.ledgerRead&&v1.z==15,"migration preserves progress and position");
                var page=GameState.Decode("{\"saveVersion\":1,\"scene\":\"OldTown\",\"pageFound\":true,\"keyFound\":true}");
                Check(page.roasterSolved&&page.keyFound,"page migration");
                Check(GameState.Decode("{\"saveVersion\":9,\"scene\":\"OldTown\"}")==null,"future version rejected");
                Check(GameState.Decode("{\"saveVersion\":2,\"scene\":\"Unknown\"}")==null,"invalid scene rejected");
                var invalid=GameState.Decode("{\"saveVersion\":2,\"scene\":\"CoffeeCafe\",\"x\":9999,\"z\":-9999}");
                Check(invalid.x==-8&&invalid.z==-3,"invalid position recovers at café entry");
                var s=new SaveData();Check(!HeatReveal.Solve(s,65),"receipt required");s.receiptFound=true;
                Check(!HeatReveal.Solve(s,59.9f)&&!HeatReveal.Solve(s,70.1f)&&s.receiptFound,"wrong heat retains receipt");
                Check(HeatReveal.Valid(60)&&HeatReveal.Valid(70),"inclusive heat band");
                Check(HeatReveal.Solve(s,65)&&!HeatReveal.Solve(s,65)&&s.evidence.Count==1,"one-time heat evidence");
                foreach(string id in new[]{"amphitrite","adonis","neptune","diana"}){s.Discover("fountain."+id);s.Discover("fountain."+id);}Check(s.FountainCount==4,"unique discoveries");
                s.scene="CoffeeCafe";s.spawnId="cafe.stairs";s.x=7;s.z=-2;GameState.Current=s;GameState.Save();
                GameState.Current=null;Check(GameState.Load()&&GameState.Current.roasterSolved&&GameState.Current.x==7,"transition reload");
                GameState.Save();File.WriteAllText(GameState.PathName,"damaged");GameState.Current=null;
                Check(GameState.Load()&&GameState.Current.roasterSolved,"backup recovery");GameState.Save();
                Check(GameState.Decode(File.ReadAllText(GameState.PathName+".bak"))!=null,"recovery preserves good backup");
                File.Delete(GameState.PathName);File.Delete(GameState.PathName+".bak");
                File.WriteAllText(Path.Combine(dir,"lviv_save_v1.json"),"broken");File.WriteAllText(Path.Combine(dir,"lviv_save_v1.json.bak"),"{\"saveVersion\":1,\"scene\":\"CoffeeMine\",\"cartsSolved\":true}");
                Check(GameState.Load()&&GameState.Current.cartsSolved&&GameState.Current.roasterSolved,"legacy backup migration");
                Debug.Log("LVIV_V02_CHECKS_PASS "+checks);
            }
            finally{GameState.Current=prior;GameState.TestDirectory=null;Directory.Delete(dir,true);}
        }
    }
}
