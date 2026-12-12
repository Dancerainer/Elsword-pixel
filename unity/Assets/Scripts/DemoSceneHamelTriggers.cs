using System;
using System.Collections.Generic;
using UnityEngine;

namespace ElswordPixel {
    public sealed partial class DemoScene {
        static bool IsHamelForegroundShell(string name) {
            // These exported groups contain camera-facing masonry or cave
            // walls alongside traversable ledges. The shared reveal pass
            // classifies their individual faces against the room's floors.
            switch (name) {
                case "TRIGGER_HAMEL_FROZEN_WATER_HALL_STAGE2_ELEVATOR.X":
                case "TRIGGER_HAMEL_FROZEN_WATER_TEMPLE_S4_BRIDGE.X":
                case "Hamel_Frozen_Water_Hall_Stage2_End.Y":
                case "ANCIENT_WATERWAY_S3_ALPA_TOPNI1.X":
                case "HAMEL_WATERWAY_S4_TOPNI1.X":
                case "Hamel_Water_Temple_Entry_S4_Cavewall.Y":
                case "Hamel_Cave_Of_Magmanta_Stage3_Road10.Y":
                case "RESIAM_s1_Gr14.Y":
                case "Hamel_Resiam_Stage2_Mesh06.Y":
                case "Hamel_Resiam_Stage3_Ground.Y":
                case "Hamel_Resiam_Stage3_Ground5.Y":
                case "Hamel_Resiam_Underwater_Stage1_Coral.Y":
                case "Hamel_Resiam_Underwater_Stage2_Coral.Y":
                case "Hamel_Resiam_Underwater_Stage1_Cliff_UW.Y":
                case "Hamel_Resiam_Underwater_Stage1_Mesh06.Y":
                case "Hamel_Resiam_Underwater_Stage2_Mesh05.Y":
                case "Hamel_Resiam_Underwater_Stage4_Mesh05.Y":
                case "Hamel_Resiam_Underwater_Stage_Boss_Mesh01.Y":
                case "Hamel_Resiam_Underwater_Stage_Boss_Mesh02.Y":
                case "Hamel_Resiam_Underwater_Stage_Boss_Building_Hide01.Y":
                case "Hamel_Resiam_Underwater_Stage_Boss_Building_Hide02.Y":
                case "ANCIENT_WATERWAY_S1_GR20.Y":
                case "ANCIENT_WATERWAY_S3_Gr_upHid.Y":
                case "ANCIENT_WATERWAY_S3_Gr_up6.Y":
                case "ANCIENT_WATERWAY_S3_Gr_down1.Y":
                case "Hamel_Waterway_S4_Gr9.Y":
                case "Hamel_Waterway_S4_Gr16.Y":
                case "Hamel_Waterway_S4_Gr17.Y":
                case "Hamel_Waterway_S4_Gr19.Y":
                case "Hamel_Waterway_S4_Gr22.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR4.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR8.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR11.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR14.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR18.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR19.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR21.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR25.Y":
                case "ANCIENT_WATERWAY_CORE_S1_GR29.Y":
                case "Hamel_WATERWAY_CORE_S3_gr12.Y":
                case "Hamel_WATERWAY_CORE_S3_gr15.Y":
                case "Hamel_WATERWAY_CORE_S3_gr23.Y":
                case "Hamel_Water_Temple_Entry_S1_Road01.Y":
                case "Hamel_Water_Temple_Entry_S1_Linn06.Y":
                case "Hamel_Water_Temple_Entry_S4_Crystal2.Y":
                case "Hamel_Cave_Of_Magmanta_Stage3_Land2-02.Y":
                case "Hamel_Cave_Of_Magmanta_Stage3_Land05.Y":
                case "Hamel_Cave_Of_Magmanta_Stage3_GateRock04.Y":
                case "Hamel_Cave_Of_Magmanta_Stage3_GateEl01.Y":
                case "Hamel_Frozen_Water_Temple_S1_back.Y":
                case "Hamel_Frozen_Water_Temple_S1_Gr1.Y":
                case "Hamel_Frozen_Water_Temple_S1_Gr6.Y":
                case "Hamel_Frozen_Water_Temple_S3-1_back.Y":
                case "Hamel_Frozen_Water_Temple_S3-1_gr7.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr1.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr4.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr5.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr7.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr9.Y":
                case "Hamel_Frozen_Water_Temple_S4_ice5.Y":
                case "Hamel_Frozen_Water_Temple_S4_ice6.Y":
                case "Hamel_Frozen_Water_Hall_Stage1_Back.Y":
                case "Hamel_Frozen_Water_Hall_Stage1_Gr8.Y":
                case "Hamel_Frozen_Water_Hall_Stage2_Elevator.Y":
                case "Hamel_Frozen_Water_Hall_Stage3_Elevator_A_A.Y":
                case "Frozen_Water_Hall_Stage5_Jungang02_H.Y":
                case "Frozen_Water_Hall_Stage5_Teleport.Y":
                case "Hamel_Resiam_Underwater_Stage1_Mesh03.Y":
                case "ANCIENT_WATERWAY_S3_Gr_up1.Y":
                case "ANCIENT_WATERWAY_S3_Gr_up11.Y":
                case "Hamel_Water_Temple_Entry_S1_Cavewall.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr2.Y":
                case "Hamel_Frozen_Water_Temple_S4_gr3.Y":
                case "Hamel_Frozen_Water_Hall_Stage5_DoorLR.Y":
                    return true;
                default:
                    return false;
            }
        }
        [Serializable] sealed class HamelPose {
            public int offset, frames;
            public float duration;
            public float[] origin, unit;
        }
        [Serializable] sealed class HamelTrap {
            public int trigger;
            public float delay;
            public HamelPose wait, play;
        }
        sealed class HamelMovingPart {
            public Mesh mesh;
            public Vector3[] bind, output;
            public HamelTrap trap;
            public DepthPart occluder;
            public int lastOffset = -1;
        }
        readonly List<HamelMovingPart> hamelMovingParts = new List<HamelMovingPart>();
        byte[] hamelPoseBytes;

        void BuildHamelTriggers(NativeScene source) {
            if (string.IsNullOrEmpty(source.triggerBytes)) return;
            hamelPoseBytes = Resources.Load<TextAsset>(source.triggerBytes).bytes;
            for (int i=0; i<source.parts.Length; i++) {
                var trap = source.parts[i].trap;
                if (trap?.wait == null || trap.wait.frames == 0) continue;
                var mesh = nativeRoot.GetChild(i).GetComponent<MeshFilter>().sharedMesh;
                mesh.MarkDynamic();
                // Native world parts and depth records are registered in scene order.
                var depth=nativeSceneOccludersR1461[i];
                hamelMovingParts.Add(new HamelMovingPart {
                    mesh=mesh, bind=mesh.vertices, output=new Vector3[mesh.vertexCount], trap=trap, occluder=depth
                });
            }
            UpdateHamelTriggers();
        }
        void UpdateHamelTriggers() {
            foreach (var item in hamelMovingParts) {
                float time = game.HamelTriggerAge(item.trap.trigger) - item.trap.delay;
                var pose = time < 0 ? item.trap.wait : item.trap.play;
                int frame = pose.frames <= 1 || time <= 0 ? 0 :
                    Mathf.RoundToInt(Mathf.Clamp01(time / pose.duration) * (pose.frames - 1));
                bool skin = pose.origin != null && pose.origin.Length == 3;
                int offset = pose.offset + frame * (skin ? item.output.Length * 6 : 48);
                if (item.lastOffset == offset) continue;
                item.lastOffset = offset;
                if (skin) {
                    Vector3 origin=NativeV(pose.origin), unit=NativeV(pose.unit);
                    for (int i=0; i<item.output.Length; i++, offset+=6)
                        item.output[i] = origin + Vector3.Scale(unit, new Vector3(
                            BitConverter.ToUInt16(hamelPoseBytes,offset), BitConverter.ToUInt16(hamelPoseBytes,offset+2),
                            BitConverter.ToUInt16(hamelPoseBytes,offset+4)));
                } else {
                    var matrix = Matrix4x4.identity;
                    for (int row=0; row<3; row++)
                        for (int col=0; col<4; col++, offset+=4)
                            matrix[row,col]=BitConverter.ToSingle(hamelPoseBytes,offset);
                    for (int i=0; i<item.output.Length; i++) item.output[i]=matrix.MultiplyPoint3x4(item.bind[i]);
                }
                item.mesh.vertices = item.output;
                item.mesh.RecalculateBounds();
                // Keep the ray tests on the animated lift and bridge. A reused
                // depth image would still hide actors at the old position.
                item.occluder.triangles=item.output;
                hasDepthImage=false;
                plateIsCurrent=false;
            }
        }
        void ClearHamelTriggers() {
            hamelMovingParts.Clear();
            hamelPoseBytes = null;
        }
    }
}
