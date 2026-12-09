using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Reproduce una animación en bucle en un modelo (aliados: el chismoso respira quieto). (Saldaña)
public class AnimarEnBucle : MonoBehaviour
{
    PlayableGraph grafo;
    AnimationClipPlayable p;
    AnimationClip clip;
    float t;

    public void Iniciar(AnimationClip c)
    {
        clip = c;
        var animator = GetComponent<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        grafo = PlayableGraph.Create("Aliado");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        p = AnimationClipPlayable.Create(grafo, clip);
        p.SetSpeed(0);
        AnimationPlayableOutput.Create(grafo, "Animación", animator).SetSourcePlayable(p);
        grafo.Play();
        t = Random.value * clip.length;
    }

    void LateUpdate()
    {
        if (!grafo.IsValid() || clip == null) return;
        t = Mathf.Repeat(t + Time.deltaTime, clip.length);
        p.SetTime(t);
        grafo.Evaluate(0f);
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }
}
