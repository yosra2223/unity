"""Prépare les ressources originales et les scènes d'entrée (sans Unity Editor)."""
from pathlib import Path
import json, math, struct, wave, uuid
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'Assets/FireReadyVR'
RES = ASSETS / 'Resources'
RES.mkdir(parents=True, exist_ok=True)

def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, 'FireReadyVR/' + str(path).replace('\\','/')).hex

def save(relative, content):
    path = ROOT / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding='utf-8')

actions, bindings = [], []
def action(name, kind, control, paths):
    actions.append(dict(name=name, type=kind, id=guid(name), expectedControlType=control, processors='', interactions='', initialStateCheck=kind != 'Button'))
    for path in paths:
        bindings.append(dict(name='', id=guid(name+path), path=path, interactions='', processors='', groups='', action=name, isComposite=False, isPartOfComposite=False))

action('Look','Value','Vector2',['<Mouse>/delta'])
action('InteractPC','Button','Button',['<Keyboard>/e'])
action('Crouch','Button','Button',['<Keyboard>/leftCtrl','<Keyboard>/rightCtrl'])
action('MovePC','Value','Vector2',[])
for layout, keys in [('WASD',('w','s','a','d')),('ZQSD',('z','s','q','d'))]:
    bindings.append(dict(name=layout,id=guid(layout),path='2DVector',action='MovePC',isComposite=True,isPartOfComposite=False))
    for part,key in zip(('up','down','left','right'),keys):
        bindings.append(dict(name=part,id=guid(layout+part),path='<Keyboard>/'+key,action='MovePC',isComposite=False,isPartOfComposite=True))
action('MoveVR','Value','Vector2',['<XRController>{LeftHand}/primary2DAxis'])
action('TurnVR','Value','Vector2',['<XRController>{RightHand}/primary2DAxis'])
action('PauseVR','Button','Button',['<XRController>{LeftHand}/menuButton'])
action('HeadPosition','Value','Vector3',['<XRHMD>/centerEyePosition'])
action('HeadRotation','Value','Quaternion',['<XRHMD>/centerEyeRotation'])
action('HeadTrackingState','Value','Integer',['<XRHMD>/trackingState'])
for side in ('Left','Right'):
    prefix='<XRController>{'+side+'Hand}/'
    action(side+'Position','Value','Vector3',[prefix+'devicePosition'])
    action(side+'Rotation','Value','Quaternion',[prefix+'deviceRotation'])
    action(side+'TrackingState','Value','Integer',[prefix+'trackingState'])
    action(side+'Select','Button','Button',[prefix+'triggerPressed'])
    action(side+'Grip','Button','Button',[prefix+'gripPressed'])
save('Assets/FireReadyVR/Resources/FireReadyInput.inputactions',json.dumps(dict(name='FireReadyInput',maps=[dict(name='Evacuation',id=guid('map'),actions=actions,bindings=bindings)],controlSchemes=[]),indent=2))

for name,seconds,frequency in [('Alarm',2.0,600),('Confirm',.18,880),('Warning',.35,220)]:
    with wave.open(str(RES/(name+'.wav')),'wb') as out:
        rate=22050
        out.setparams((1,2,rate,0,'NONE','not compressed'))
        samples=[]
        for i in range(int(rate*seconds)):
            t=i/rate
            f=frequency+(140*math.sin(2*math.pi*t) if name=='Alarm' else 0)
            envelope=min(1,t*50)*min(1,(seconds-t)*50)
            samples.append(struct.pack('<h',int(7500*envelope*math.sin(2*math.pi*f*t))))
        out.writeframes(b''.join(samples))
image=Image.new('RGBA',(64,64))
for y in range(64):
    for x in range(64):
        r=math.hypot((x-31.5)/31.5,(y-31.5)/31.5)
        image.putpixel((x,y),(255,255,255,int(150*max(0,1-r)**2)))
image.save(RES/'Smoke.png')

bootstrap_guid=guid('Assets/FireReadyVR/Scripts/Core/SceneBootstrap.cs')
for menu,name in [(True,'MainMenu'),(False,'Module4_Evacuation')]:
    scene=f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &100
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: 101}}
  - component: {{fileID: 102}}
  m_Layer: 0
  m_Name: FireReadyVR Scene Entry
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!4 &101
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 100}}
  serializedVersion: 2
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 0}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
--- !u!114 &102
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 100}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {bootstrap_guid}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  mainMenu: {int(menu)}
--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {{fileID: 101}}
'''
    save('Assets/FireReadyVR/Scenes/'+name+'.unity',scene)

for folder in ('Prefabs','Models','Materials','Audio','XR'):
    (ASSETS/folder).mkdir(exist_ok=True)
for file in ASSETS.rglob('*'):
    if file.suffix in ('.cs','.unity','.asmdef'):
        relative=file.relative_to(ROOT).as_posix()
        importer='MonoImporter' if file.suffix=='.cs' else 'AssemblyDefinitionImporter' if file.suffix=='.asmdef' else 'DefaultImporter'
        extra='  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n' if file.suffix=='.cs' else ''
        save(relative+'.meta',f'fileFormatVersion: 2\nguid: {guid(relative)}\n{importer}:\n  externalObjects: {{}}\n'+extra+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n')

save('ProjectSettings/EditorBuildSettings.asset',f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
  - enabled: 1
    path: Assets/FireReadyVR/Scenes/MainMenu.unity
    guid: {guid('Assets/FireReadyVR/Scenes/MainMenu.unity')}
  - enabled: 1
    path: Assets/FireReadyVR/Scenes/Module4_Evacuation.unity
    guid: {guid('Assets/FireReadyVR/Scenes/Module4_Evacuation.unity')}
  m_configObjects: {{}}
''')
manifest_path=ROOT/'Packages/manifest.json'
manifest=json.loads(manifest_path.read_text(encoding='utf-8-sig'))
manifest['dependencies']['com.unity.inputsystem']='1.20.0'
manifest['dependencies']['com.unity.test-framework']='1.8.0'
manifest['dependencies']['com.unity.xr.management']='4.7.0'
manifest['dependencies']['com.unity.xr.core-utils']='2.6.0'
manifest_path.write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf-8')
lock=ROOT/'Packages/packages-lock.json'
if lock.exists(): lock.unlink()
print('Ressources, métadonnées et deux scènes d\'entrée préparées.')
