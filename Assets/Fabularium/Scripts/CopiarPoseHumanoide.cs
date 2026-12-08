using UnityEngine;

// Faz a Narizinho copiar, a cada quadro, a pose do esqueleto da Ellen.
// A Ellen do kit é animada como "Generic", então usamos um avatar humanoide
// criado só para ler o esqueleto dela (avatarOrigem). Toda a lógica, animações,
// IK e armas do kit continuam iguais; a Ellen só fica com as malhas escondidas.
// Depois de copiar a pose, alinhamos o quadril da Narizinho ao da Ellen no mundo
// (posição e orientação), para ela andar, girar e pular exatamente junto.
[DefaultExecutionOrder(10000)]
public class CopiarPoseHumanoide : MonoBehaviour
{
    public Avatar avatarOrigem;      // avatar humanoide do esqueleto da Ellen
    public Transform raizOrigem;     // raiz usada para criar esse avatar (o próprio prefab)
    public Animator destino;         // Animator da Narizinho (sem controller)
    public bool esconderMalhasDaOrigem = true;

    HumanPoseHandler deOrigem, paraDestino;
    HumanPose pose;
    Transform eQuadril, eColuna, eCoxaE, eCoxaD;
    Transform nQuadril, nColuna, nCoxaE, nCoxaD;

    void Start()
    {
        if (raizOrigem == null) raizOrigem = transform;
        deOrigem = new HumanPoseHandler(avatarOrigem, raizOrigem);
        paraDestino = new HumanPoseHandler(destino.avatar, destino.transform);
        destino.enabled = false; // a pose vem só da cópia

        eQuadril = Achar("Ellen_Hips"); eColuna = Achar("Ellen_Spine");
        eCoxaE = Achar("Ellen_Left_UpperLeg"); eCoxaD = Achar("Ellen_Right_UpperLeg");
        nQuadril = destino.GetBoneTransform(HumanBodyBones.Hips);
        nColuna = destino.GetBoneTransform(HumanBodyBones.Spine);
        nCoxaE = destino.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        nCoxaD = destino.GetBoneTransform(HumanBodyBones.RightUpperLeg);

        if (esconderMalhasDaOrigem)
        {
            // luzes ciano presas no peito e no pescoço da Ellen (o brilho da roupa dela)
            foreach (var l in GetComponentsInChildren<Light>(true))
                if (!l.transform.IsChildOf(destino.transform) && l.transform.parent != null
                    && l.transform.parent.name.StartsWith("Ellen_"))
                    l.enabled = false;
        }
        if (esconderMalhasDaOrigem)
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!r.transform.IsChildOf(destino.transform) && r.name.StartsWith("Ellen"))
                {
                    // o kit liga/desliga 'enabled' e troca materiais (surgir, dano, reflexo na água),
                    // então tiramos a malha: sem malha não há o que desenhar em câmera nenhuma
                    r.forceRenderingOff = true;
                    r.sharedMesh = null;
                }
    }

    Transform Achar(string nome)
    {
        foreach (var t in raizOrigem.GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    static Quaternion Base(Transform quadril, Transform coluna, Transform coxaE, Transform coxaD)
    {
        Vector3 cima = (coluna.position - quadril.position).normalized;
        Vector3 direita = (coxaD.position - coxaE.position).normalized;
        return Quaternion.LookRotation(Vector3.Cross(direita, cima), cima);
    }

    void LateUpdate()
    {
        if (deOrigem == null) return;
        deOrigem.GetHumanPose(ref pose);
        paraDestino.SetHumanPose(ref pose);

        // alinha o quadril (e com ele o corpo todo) ao da Ellen
        Quaternion qE = Base(eQuadril, eColuna, eCoxaE, eCoxaD);
        Quaternion qN = Base(nQuadril, nColuna, nCoxaE, nCoxaD);
        nQuadril.rotation = qE * Quaternion.Inverse(qN) * nQuadril.rotation;
        nQuadril.position = eQuadril.position;
    }

    void OnDestroy()
    {
        deOrigem?.Dispose();
        paraDestino?.Dispose();
    }
}
