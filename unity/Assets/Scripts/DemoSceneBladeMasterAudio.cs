using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        readonly HashSet<Effect> bmSoundEffects=new HashSet<Effect>();
        readonly List<Effect> bmSoundRetired=new List<Effect>();
        float bmSoundLastTime=-1;
        readonly TimedSound bmSwordSound=new TimedSound{sound="slash",volume=.32f};
        readonly TimedSound bmHeavySwordSound=new TimedSound{sound="powerslash",volume=.34f};
        readonly TimedSound bmArmSound=new TimedSound{sound="swing_medium01",volume=.38f};
        readonly TimedSound bmCannonSound=new TimedSound{sound="fire",volume=.35f};
        readonly TimedSound bmEnergySound=new TimedSound{sound="energy",volume=.32f};

        void TickBladeMasterAudio(string clip,bool changed){
            if(!game.IsBladeMaster){bmSoundEffects.Clear();bmSoundLastTime=-1;return;}
            if(game.elapsed<bmSoundLastTime)bmSoundEffects.Clear();
            bmSoundLastTime=game.elapsed;
            if(changed&&clip.StartsWith("bm-",StringComparison.Ordinal)&&game.ActiveSkillId=="")
                PlayNativeSoundAt(clip.Contains("x")?bmArmSound:bmSwordSound,80,0,1.08f);
            // Listen to the same emitted contacts that own the visuals, including empty swings.
            // Each pulse plays once even when hit-stop freezes it for several rendered frames.
            foreach(var effect in game.effects){
                if(effect.type==null||!effect.type.StartsWith("bm-",StringComparison.Ordinal)||!bmSoundEffects.Add(effect))continue;
                bool cannon=effect.type.Contains("cannon")||effect.type=="bm-seven-burst"||effect.type=="bm-flame-sword";
                bool energy=effect.type.Contains("shockwave")||effect.type=="bm-bloody-accel"||effect.type=="bm-giga-drive";
                PlayNativeSoundAt(cannon?bmCannonSound:energy?bmEnergySound:effect.phase==0?bmHeavySwordSound:bmSwordSound,80,0,1.04f);
            }
            bmSoundRetired.Clear();
            foreach(var effect in bmSoundEffects)if(effect.age>=effect.lifetime||!game.effects.Contains(effect))bmSoundRetired.Add(effect);
            foreach(var effect in bmSoundRetired)bmSoundEffects.Remove(effect);
        }
    }
}
