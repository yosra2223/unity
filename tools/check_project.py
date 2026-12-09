"""Contrôles statiques du projet, indépendants d'Unity Editor."""
from pathlib import Path
import json, re, uuid, shutil, subprocess

root=Path(__file__).resolve().parents[1]
assets=root/'Assets/FireReadyVR'

def refresh_metadata():
    for file in assets.rglob('*'):
        if file.suffix not in ('.cs','.asmdef','.unity'):
            continue
        meta=Path(str(file)+'.meta')
        if meta.exists():
            continue
        relative=file.relative_to(root).as_posix()
        guid=uuid.uuid5(uuid.NAMESPACE_URL,'FireReadyVR/'+relative).hex
        importer={'.cs':'MonoImporter','.asmdef':'AssemblyDefinitionImporter','.unity':'DefaultImporter'}[file.suffix]
        extra='  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n' if file.suffix=='.cs' else ''
        meta.write_text(f'fileFormatVersion: 2\nguid: {guid}\n{importer}:\n  externalObjects: {{}}\n'+extra+'  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')

if __name__=='__main__':
    import sys
    if '--refresh-metadata' in sys.argv:
        refresh_metadata()
    metas={}
    for meta in (root/'Assets').rglob('*.meta'):
        match=re.search(r'^guid: ([a-f0-9]{32})$',meta.read_text(encoding='utf-8-sig'),re.M)
        assert match, f'Métadonnée invalide : {meta}'
        guid=match.group(1)
        assert guid not in metas, f'GUID dupliqué : {meta} et {metas.get(guid)}'
        metas[guid]=meta
    sources=list(assets.rglob('*.cs'))
    for source in sources:
        assert Path(str(source)+'.meta').exists(), f'Métadonnée manquante : {source}'
    scene_scripts={}
    for scene in (assets/'Scenes').glob('*.unity'):
        for guid in re.findall(r'm_Script: .*guid: ([a-f0-9]{32})',scene.read_text()):
            scene_scripts[guid]=scene
    # Les scènes générées référencent aussi les composants XRI, UGUI et TMP des paquets.
    available=set(metas)
    for package_root in (root/'Library/PackageCache',root/'Packages'):
        needed=set(scene_scripts)-available
        if package_root.exists() and needed:
            if shutil.which('rg'):
                args=['rg','-l','-F','-g','*.cs.meta']
                for guid in needed: args+=['-e','guid: '+guid]
                found=subprocess.run(args+[str(package_root)],capture_output=True,text=True,encoding='utf-8')
                candidates=[Path(path) for path in found.stdout.splitlines()]
            else:
                candidates=package_root.rglob('*.cs.meta')
            for meta in candidates:
                match=re.search(r'^guid: ([a-f0-9]{32})$',meta.read_text(encoding='utf-8-sig'),re.M)
                if match: available.add(match.group(1))
    unresolved=set(scene_scripts)-available
    if (root/'Library/PackageCache').exists():
        assert not unresolved, f'Scripts de scène introuvables après import des paquets : {unresolved}'
    elif unresolved:
        print(f'{len(unresolved)} références de paquets à résoudre après import Unity.')
    assemblies=[json.loads(path.read_text()) for path in assets.rglob('*.asmdef')]
    assert len({assembly['name'] for assembly in assemblies})==len(assemblies)
    data=json.loads((assets/'Resources/FireReadyInput.inputactions').read_text())
    actions=data['maps'][0]['actions']
    names={action['name'] for action in actions}
    assert len(names)==len(actions)
    assert {'MovePC','MoveVR','TurnVR','HeadTrackingState','LeftTrackingState','RightTrackingState'}<=names
    assert all(binding['action'] in names for binding in data['maps'][0]['bindings'])
    ids=[action['id'] for action in actions]+[binding['id'] for binding in data['maps'][0]['bindings']]
    assert len(set(ids))==len(ids), 'Identifiants Input Actions dupliqués'
    for resource in ('Alarm.wav','Confirm.wav','Warning.wav','Smoke.png'):
        assert (assets/'Resources'/resource).stat().st_size>0
    for name in ('GUIDE_INSTALLATION','MODULE4_EVACUATION','ARCHITECTURE','GUIDE_TESTS','GUIDE_INTEGRATION','QUESTIONS_JURY','ASSETS_LICENSES'):
        assert (root/'Documentation'/(name+'.md')).exists()
    manifest=json.loads((root/'Packages/manifest.json').read_text(encoding='utf-8-sig'))['dependencies']
    assert 'com.unity.xr.openxr' in manifest and 'com.unity.xr.interaction.toolkit' in manifest
    assert 'com.unity.xr.arcore' not in manifest and 'com.unity.xr.arfoundation' not in manifest
    print(f'PASS : {len(sources)} sources C#, {len(assemblies)} assemblies, métadonnées, GUID, ressources, liaisons Input Actions et documentation.')
    print('Contrôles statiques uniquement : aucune scène exécutée par ces contrôles.')
