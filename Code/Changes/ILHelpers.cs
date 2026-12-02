using System;
using UnityEngine;
using RoR2;
using Mono.Cecil.Cil;
using MonoDetour;
using MonoDetour.Cil;
using MonoDetour.DetourTypes;
using MonoDetour.HookGen;
using MonoMod.Cil;
using RoR2.Projectile;
using System.Text;
using MonoDetour.Cil.Analysis;
namespace DamageSourceForEquipment.Changes;


internal static class ILHelpers
{
    internal static void LogILInstructions(this ILWeaver w)
    {
        foreach (Instruction instruction in w.Instructions)
        {
            Log.Warning(instruction);
        }
    }



    internal static void OverrideDamageInfoDamageSource(DamageSource damageSource, ILManipulationInfo info)
    {
        ILWeaver w = new(info);

        ILWeaverResult firstMatch = w.MatchRelaxed(
            x => x.MatchStfld<DamageInfo>("damageType") && w.SetCurrentTo(x)
        );
        if (firstMatch.IsValid)
        {
            w.InsertBeforeCurrent(
                w.CreateDelegateCall((DamageTypeCombo damageTypeCombo) =>
                {
                    damageTypeCombo.damageSource = damageSource;
                    return damageTypeCombo;
                })
            );
        }
        else
        {
            w.MatchRelaxed(
                x => x.MatchNewobj<DamageInfo>(),
                x => x.MatchDup() && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertAfterCurrent(
                w.CreateDelegateCall((DamageInfo damageInfo) =>
                {
                    damageInfo.damageType.damageSource = damageSource;
                    return damageInfo;
                })
            );
        }
    }



    internal static class Projectiles
    {
        internal static void AddDamageTypeComboToFireProjectileInfo(DamageTypeCombo damageTypeCombo, ILManipulationInfo info)
        {
            ILWeaver w = new(info);
            w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<ProjectileManager>("FireProjectile") && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertBeforeCurrent(
                w.CreateDelegateCall((FireProjectileInfo fireProjectileInfo) =>
                {
                    if (!fireProjectileInfo.damageTypeOverride.HasValue)
                    {
                        fireProjectileInfo.damageTypeOverride = new DamageTypeCombo?(damageTypeCombo);
                    }
                    else
                    {
                        // why do i gotta do it like this, this is dumb
                        DamageTypeCombo tempDamageTypeOverrideValue = fireProjectileInfo.damageTypeOverride.Value;
                        tempDamageTypeOverrideValue.damageSource = damageTypeCombo.damageSource;
                        fireProjectileInfo.damageTypeOverride = tempDamageTypeOverrideValue;
                    }

                    return fireProjectileInfo;
                })
            );
        }


        internal static void AddDamageTypeComboToFireProjectileInfo(DamageTypeCombo damageTypeCombo, ILWeaver w)
        {
            w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<ProjectileManager>("FireProjectile") && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertBeforeCurrent(
                w.CreateDelegateCall((FireProjectileInfo fireProjectileInfo) =>
                {
                    if (!fireProjectileInfo.damageTypeOverride.HasValue)
                    {
                        fireProjectileInfo.damageTypeOverride = new DamageTypeCombo?(damageTypeCombo);
                    }
                    else
                    {
                        // why do i gotta do it like this, this is dumb
                        DamageTypeCombo tempDamageTypeOverrideValue = fireProjectileInfo.damageTypeOverride.Value;
                        tempDamageTypeOverrideValue.damageSource = damageTypeCombo.damageSource;
                        fireProjectileInfo.damageTypeOverride = tempDamageTypeOverrideValue;
                    }

                    return fireProjectileInfo;
                })
            );
        }


        internal static void OverrideFireProjectileWithoutDamageType(DamageTypeCombo damageTypeCombo, ILManipulationInfo info)
        {
            ILWeaver w = new(info);

            w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<ProjectileManager>("FireProjectileWithoutDamageType") && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertBeforeCurrent(
                w.CreateDelegateCall(() =>
                {
                    return new DamageTypeCombo?(damageTypeCombo);
                })
            );
            w.ReplaceCurrent(
                w.Create<ProjectileManager>(OpCodes.Callvirt, "FireProjectile")
            );

            //w.LogILInstructions();
        }


        internal static void OverrideAllFireProjectileWithoutDamageType(DamageTypeCombo damageTypeCombo, ILWeaver w)
        {
            w.MatchMultipleRelaxed(
                onMatch: w2 =>
                {
                    w2.InsertBeforeCurrent(
                        w2.CreateDelegateCall(() =>
                        {
                            return new DamageTypeCombo?(damageTypeCombo);
                        })
                    )
                    .ReplaceCurrent(
                        w2.Create<ProjectileManager>(OpCodes.Callvirt, "FireProjectile")
                    );
                },
                x => x.MatchCallvirt<ProjectileManager>("FireProjectileWithoutDamageType") && w.SetCurrentTo(x)
            ).ThrowIfFailure();
        }



        internal static void ReplaceNullDamageSourceInFireProjectile(DamageSource damageSource, ILManipulationInfo info)
        {
            ILWeaver w = new(info);
            w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<ProjectileManager>("FireProjectile") && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertBeforeCurrent(
                w.CreateDelegateCall((DamageTypeCombo damageTypeCombo) =>
                {
                    damageTypeCombo.damageSource = damageSource;
                    return damageTypeCombo;
                })
            );
        }
    }



    internal static class BlastAttacks
    {
        internal static void OverrideBlastAttackDamageSource(DamageSource damageSource, ILManipulationInfo info)
        {
            ILWeaver w = new(info);

            ILWeaverResult matchedFire = w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<BlastAttack>("Fire") && w.SetCurrentTo(x)
            );
            if (!matchedFire.IsValid)
            {
                w.MatchRelaxed(
                    x => x.MatchNewobj<BlastAttack>(),
                    x => x.MatchStfld(out _) && w.SetCurrentTo(x)
                ).ThrowIfFailure();
            }

            w.InsertBeforeCurrent(
                w.CreateDelegateCall((BlastAttack blastAttack) =>
                {
                    blastAttack?.damageType.damageSource = damageSource;
                    return blastAttack;
                })
            );
        }
    }



    internal static class OverlapAttacks
    {
        internal static void AddDamageSourceToOverlapAttack(DamageSource damageSource, ILManipulationInfo info)
        {
            ILWeaver w = new(info);
            w.MatchRelaxed(
                x => x.MatchNewobj<OverlapAttack>() && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .CurrentToNext()
            .InsertBeforeCurrent(
                w.CreateDelegateCall((OverlapAttack overlapAttack) =>
                {
                    overlapAttack?.damageType.damageSource = damageSource;
                    return overlapAttack;
                })
            );
        }
    }



    internal static class BulletAttacks
    {
        internal static void OverrideBulletAttackDamageSource(DamageSource damageSource, ILManipulationInfo info)
        {
            ILWeaver w = new(info);
            w.MatchRelaxed(
                x => x.MatchCallOrCallvirt<BulletAttack>("Fire") && w.SetCurrentTo(x)
            ).ThrowIfFailure()
            .InsertBeforeCurrent(
                w.CreateDelegateCall((BulletAttack bulletAttack) =>
                {
                    bulletAttack?.damageType.damageSource = damageSource;
                    return bulletAttack;
                })
            );
        }
    }
}