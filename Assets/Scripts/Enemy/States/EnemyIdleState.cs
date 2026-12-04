using System.Text;
using UnityEngine;

public class EnemyIdleState : IState, IDescribedState
{
    public enum IdleActionType
    {
        NarrowScan,
        AlertWideScan,
        GuardStep,
        RearFlankCheck
    }

    public struct IdleBehaviorOption
    {
        public float Duration;
        public IdleActionType ActionType;
        public float ScanAngleAmplitude;
        public float ScanSpeed;

        public IdleBehaviorOption(
            float duration,
            IdleActionType actionType = IdleActionType.NarrowScan,
            float scanAngleAmplitude = 35f,
            float scanSpeed = 2f)
        {
            Duration = duration;
            ActionType = actionType;
            ScanAngleAmplitude = scanAngleAmplitude;
            ScanSpeed = scanSpeed;
        }
    }

    private readonly IEnemyContext context;
    private readonly IdleRouletteWeightEvaluator weightEvaluator;
    private readonly RouletteWheelSelection<IdleBehaviorOption> roulette;
    private readonly StringBuilder logBuilder = new StringBuilder(160);

    private float currentTimer;
    private IdleBehaviorOption currentOption;
    private Quaternion originalRotation;
    private float scanAngleTimer;
    private string currentDescription;

    public EnemyIdleState(IEnemyContext context)
    {
        this.context = context;
        this.weightEvaluator = new IdleRouletteWeightEvaluator(context);

        roulette = new RouletteWheelSelection<IdleBehaviorOption>();

        // Opción 1 (Dinámica): Escaneo rápido de sector frontal (alta en calma, baja en alerta)
        roulette.AddItem(
            new IdleBehaviorOption(
                duration: 2.0f,
                actionType: IdleActionType.NarrowScan,
                scanAngleAmplitude: 28f,
                scanSpeed: 2.6f),
            weightProvider: weightEvaluator.EvaluateNarrowScanWeight,
            description: "Inspección Corta (2.0s)");

        // Opción 2 (Dinámica): Vigilancia amplia de alerta (sube por cercanía, corrida del jugador o alarma reciente)
        roulette.AddItem(
            new IdleBehaviorOption(
                duration: 4.0f,
                actionType: IdleActionType.AlertWideScan,
                scanAngleAmplitude: 105f,
                scanSpeed: 2.2f),
            weightProvider: weightEvaluator.EvaluateAlertWideScanWeight,
            description: "Vigilancia Activa 360° (4.0s)");

        // Opción 3 (Dinámica): Ronda corta de guardia (sube con pasillo despejado; cae frente a muros o ratas)
        roulette.AddItem(
            new IdleBehaviorOption(
                duration: 3.5f,
                actionType: IdleActionType.GuardStep,
                scanAngleAmplitude: 45f,
                scanSpeed: 1.8f),
            weightProvider: weightEvaluator.EvaluateGuardStepWeight,
            description: "Ronda Corta de Guardia (3.5s)");

        // Opción 4 (Dinámica): Chequeo táctico de retaguardia 180° (sube si el jugador está detrás o con poca munición)
        roulette.AddItem(
            new IdleBehaviorOption(
                duration: 2.5f,
                actionType: IdleActionType.RearFlankCheck,
                scanAngleAmplitude: 180f,
                scanSpeed: 2.4f),
            weightProvider: weightEvaluator.EvaluateRearFlankCheckWeight,
            description: "Chequeo Retaguardia 180° (2.5s)");
    }

    public string StatusLabel => string.IsNullOrEmpty(currentDescription) ? "GUARDIA" : "GUARDIA: " + currentDescription;

    public NpcAlertLevel AlertLevel =>
        (currentOption.ActionType == IdleActionType.AlertWideScan || currentOption.ActionType == IdleActionType.RearFlankCheck)
            ? NpcAlertLevel.Suspicious
            : NpcAlertLevel.Calm;

    public void Enter()
    {
        context.Mover.Move(Vector3.zero, 0f);

        originalRotation = context.Transform.rotation;
        scanAngleTimer = 0f;

        var chosenItem = roulette.SelectItem();
        currentOption = chosenItem.Value;
        currentTimer = currentOption.Duration;
        currentDescription = chosenItem.Description;

        LogDynamicWeights(chosenItem);
    }

    public void Update()
    {
        if (context.Vision != null && context.Vision.CanSeeTarget)
        {
            context.StateMachine.ChangeState(context.AlertState);
            return;
        }

        scanAngleTimer += Time.deltaTime * currentOption.ScanSpeed;

        if (currentOption.ActionType == IdleActionType.GuardStep)
        {
            // Da pasos cortos de avance y retroceso vigilando el área
            float marchWave = Mathf.Sin(scanAngleTimer);
            Vector3 desiredDir = (originalRotation * Vector3.forward) * Mathf.Sign(marchWave);
            desiredDir.y = 0f;

            Vector3 steeredDir = context.Avoidance != null
                ? context.Avoidance.GetSteeredDirection(desiredDir.normalized)
                : desiredDir.normalized;

            context.Mover.Move(steeredDir, context.PatrolSpeed * 0.45f);
            context.Mover.Rotate(steeredDir);
        }
        else if (currentOption.ActionType == IdleActionType.RearFlankCheck)
        {
            context.Mover.Move(Vector3.zero, 0f);
            float progress01 = 1f - Mathf.Clamp01(currentTimer / Mathf.Max(0.01f, currentOption.Duration));
            float yawOffset = EvaluateRearFlankYaw(progress01);
            context.Transform.rotation = originalRotation * Quaternion.Euler(0f, yawOffset, 0f);
        }
        else
        {
            context.Mover.Move(Vector3.zero, 0f);
            float yawOffset = Mathf.Sin(scanAngleTimer) * currentOption.ScanAngleAmplitude;
            context.Transform.rotation = originalRotation * Quaternion.Euler(0f, yawOffset, 0f);
        }

        currentTimer -= Time.deltaTime;
        if (currentTimer <= 0f)
        {
            context.Transform.rotation = originalRotation;
            context.StateMachine.ChangeState(context.PatrolState);
        }
    }

    public void Exit()
    {
        context.Mover.Move(Vector3.zero, 0f);
    }

    private static float EvaluateRearFlankYaw(float progress01)
    {
        if (progress01 < 0.30f)
        {
            return Mathf.SmoothStep(0f, 180f, progress01 / 0.30f);
        }

        if (progress01 < 0.70f)
        {
            float holdT = (progress01 - 0.30f) / 0.40f;
            return 180f + Mathf.Sin(holdT * Mathf.PI * 2f) * 20f;
        }

        return Mathf.SmoothStep(180f, 0f, (progress01 - 0.70f) / 0.30f);
    }

    private void LogDynamicWeights(RouletteWheelSelection<IdleBehaviorOption>.RouletteItem chosenItem)
    {
        logBuilder.Clear();
        logBuilder.Append('[').Append(context.Transform.name).Append("] Ruleta Dinámica -> '")
            .Append(chosenItem.Description).Append("' | Pesos: ");

        var items = roulette.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (i > 0) logBuilder.Append(" | ");
            logBuilder.Append(items[i].Value.ActionType).Append('=').Append(items[i].Weight.ToString("F2"));
        }

        Debug.Log(logBuilder.ToString());
    }
}
