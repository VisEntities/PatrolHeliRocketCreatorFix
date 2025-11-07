/*
 * Copyright (C) 2024 Game4Freak.io
 * This mod is provided under the Game4Freak EULA.
 * Full legal terms can be found at https://game4freak.io/eula/
 */

using HarmonyLib;
using Oxide.Core.Plugins;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("Patrol Heli Rocket Creator Fix", "VisEntities", "1.0.0")]
    [Description("Sets CreatorEntity on patrol helicopter rockets so other plugins can identify heli-fired rockets.")]
    public class PatrolHeliRocketCreatorFix : RustPlugin
    {
        #region Harmony Patches

        [AutoPatch]
        [HarmonyPatch(typeof(PatrolHelicopterAI), "FireRocket")]
        public static class PatrolHelicopterAI_FireRocket_Patch
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator ilGenerator)
            {
                var instructionList = new List<CodeInstruction>(instructions);

                var createEntityMethod = AccessTools.Method(typeof(GameManager), "CreateEntity",
                    new[] { typeof(string), typeof(Vector3), typeof(Quaternion), typeof(bool) });

                var setCreatorEntityMethod = AccessTools.Method(typeof(BaseEntity), "SetCreatorEntity",
                    new[] { typeof(BaseEntity) });

                var helicopterBaseField = AccessTools.Field(typeof(PatrolHelicopterAI), "helicopterBase");

                bool sawCreateEntityCall = false;
                bool hasInjected = false;

                for (int i = 0; i < instructionList.Count; i++)
                {
                    var currentInstruction = instructionList[i];
                    yield return currentInstruction;

                    if (hasInjected)
                        continue;

                    if (!sawCreateEntityCall && currentInstruction.Calls(createEntityMethod))
                    {
                        sawCreateEntityCall = true;
                        continue;
                    }

                    if (sawCreateEntityCall && IsStoreLocal(currentInstruction.opcode))
                    {
                        var skipLabel = ilGenerator.DefineLabel();

                        yield return MakeLoadLocalFromStoreLocal(currentInstruction);
                        yield return new CodeInstruction(OpCodes.Brfalse_S, skipLabel);

                        yield return MakeLoadLocalFromStoreLocal(currentInstruction);
                        yield return new CodeInstruction(OpCodes.Ldarg_0);
                        yield return new CodeInstruction(OpCodes.Ldfld, helicopterBaseField);
                        yield return new CodeInstruction(OpCodes.Callvirt, setCreatorEntityMethod);

                        var skipNop = new CodeInstruction(OpCodes.Nop);
                        skipNop.labels.Add(skipLabel);
                        yield return skipNop;

                        hasInjected = true;
                    }
                }
            }

            private static bool IsStoreLocal(OpCode opcode)
            {
                if (opcode == OpCodes.Stloc)
                    return true;
                if (opcode == OpCodes.Stloc_S)
                    return true;
                if (opcode == OpCodes.Stloc_0)
                    return true;
                if (opcode == OpCodes.Stloc_1)
                    return true;
                if (opcode == OpCodes.Stloc_2)
                    return true;
                if (opcode == OpCodes.Stloc_3)
                    return true;
                return false;
            }

            private static CodeInstruction MakeLoadLocalFromStoreLocal(CodeInstruction storeLocalInstruction)
            {
                if (storeLocalInstruction.opcode == OpCodes.Stloc_0)
                    return new CodeInstruction(OpCodes.Ldloc_0);
                if (storeLocalInstruction.opcode == OpCodes.Stloc_1)
                    return new CodeInstruction(OpCodes.Ldloc_1);
                if (storeLocalInstruction.opcode == OpCodes.Stloc_2)
                    return new CodeInstruction(OpCodes.Ldloc_2);
                if (storeLocalInstruction.opcode == OpCodes.Stloc_3)
                    return new CodeInstruction(OpCodes.Ldloc_3);
                if (storeLocalInstruction.opcode == OpCodes.Stloc_S)
                    return new CodeInstruction(OpCodes.Ldloc_S, storeLocalInstruction.operand);
                if (storeLocalInstruction.opcode == OpCodes.Stloc)
                    return new CodeInstruction(OpCodes.Ldloc, storeLocalInstruction.operand);
                return new CodeInstruction(OpCodes.Nop);
            }
        }

        #endregion Harmony Patches
    }
}