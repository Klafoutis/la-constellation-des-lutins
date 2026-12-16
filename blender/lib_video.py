# Vidéos d'aperçu des animations (pour les voir avant Unity) : tous les clips à la suite, nom du clip affiché.
import math
import bpy
from mathutils import Vector


def _scene(taille):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    if hasattr(sc.eevee, "use_gtao"): sc.eevee.use_gtao = True
    sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x = sc.render.resolution_y = taille
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    w = bpy.data.worlds.new("w_video"); sc.world = w
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.08, 0.08, 0.1, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 1.2
    sun = bpy.data.objects.new("soleil", bpy.data.lights.new("soleil", 'SUN'))
    sun.data.energy = 3.5
    sun.rotation_euler = (math.radians(50), 0, math.radians(30))
    sc.collection.objects.link(sun)
    return sc


def _emission(nom, couleur):
    m = bpy.data.materials.new(nom); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    e = nt.nodes.new("ShaderNodeEmission"); e.inputs[0].default_value = couleur
    o = nt.nodes.new("ShaderNodeOutputMaterial"); nt.links.new(e.outputs[0], o.inputs[0])
    return m


def clips(chemin, arm, liste, centre=(0, 0, 1), rayon=1.3, taille=540, yaw=25, pitch=12, pause=10, boucles=2,
          en_boucle=("Attente", "Course", "Marche"), controle=None):
    """liste : [(titre, action)]. Les clips qui bouclent sont joués `boucles` fois ; `pause` images entre deux clips."""
    sc = _scene(taille)
    centre = Vector(centre)
    # sol (pour juger l'appui des pieds)
    bpy.ops.mesh.primitive_circle_add(vertices=48, radius=rayon * 0.9, fill_type='NGON', location=(0, 0, 0))
    sol = bpy.context.active_object
    sol.data.materials.append(_emission("sol", (0.16, 0.16, 0.19, 1)))
    # caméra orthographique de trois quarts face
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = rayon * 2; cam.data.clip_end = 100
    y, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p)))
    cam.location = centre - Vector((d.x, d.y, -d.z)) * 12
    cam.rotation_euler = (-(cam.location - centre)).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam
    # titre, attaché à la caméra (coin haut gauche)
    txt = bpy.data.objects.new("titre", bpy.data.curves.new("titre", 'FONT'))
    sc.collection.objects.link(txt)
    txt.data.size = rayon * 0.11
    txt.data.materials.append(_emission("titre", (1, 1, 1, 1)))
    txt.parent = cam
    txt.location = (-rayon * 0.94, rayon * 0.84, -2)
    # clips à la suite (NLA), maintien de la dernière pose pendant la pause
    arm.animation_data_create()
    arm.animation_data.action = None
    for t in list(arm.animation_data.nla_tracks): arm.animation_data.nla_tracks.remove(t)
    piste = arm.animation_data.nla_tracks.new()
    debut, plages = 1, []
    for titre, act in liste:
        s = piste.strips.new(titre, int(debut), act)
        s.repeat = boucles if titre in en_boucle else 1
        s.extrapolation = 'HOLD_FORWARD'
        fin = s.frame_end
        plages.append((debut, fin + pause, titre))
        debut = math.ceil(fin + pause)
    sc.frame_start, sc.frame_end = 1, int(debut) - 1

    def titre(scene, *_):
        f = scene.frame_current
        for a, b, t in plages:
            if a <= f < b:
                txt.data.body = "%s   (%.1f s)" % (t, (f - a) / scene.render.fps)
                return
    bpy.app.handlers.frame_change_pre.clear()
    bpy.app.handlers.frame_change_pre.append(titre)
    if hasattr(sc.render.image_settings, "media_type"): sc.render.image_settings.media_type = 'VIDEO'   # Blender 5
    sc.render.image_settings.file_format = 'FFMPEG'
    sc.render.ffmpeg.format = 'MPEG4'
    sc.render.ffmpeg.codec = 'H264'
    sc.render.ffmpeg.constant_rate_factor = 'HIGH'
    sc.render.ffmpeg.audio_codec = 'NONE'
    sc.render.filepath = chemin
    if controle:                                     # quelques images fixes pour vérifier le montage
        sc.render.image_settings.file_format = 'PNG'
        for f in controle:
            sc.frame_set(f); sc.render.filepath = chemin.replace(".mp4", "_%03d.png" % f)
            bpy.ops.render.render(write_still=True)
        return
    bpy.ops.render.render(animation=True)
