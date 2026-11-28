#!/usr/bin/env python3
"""Produce one runnable file per OS, or one macOS app bundle, with a tag-matched version."""
import pathlib, subprocess, shutil, zipfile, plistlib, hashlib, argparse, re, platform
root=pathlib.Path(__file__).resolve().parents[1]
RIDS=['win-x64','linux-x64','osx-x64','osx-arm64']
def validate_version(version):
    if not re.fullmatch(r'\d+\.\d+\.\d+(?:-[A-Za-z0-9.-]+)?',version):
        raise ValueError('Version must be SemVer, e.g. 0.1.0 or 0.2.0-beta.1')
    return version

def package(rid,version):
    stage=root/'build'/rid
    if stage.exists(): shutil.rmtree(stage)
    target=stage/'Lubcubs Launcher.app'/'Contents'/'MacOS' if rid.startswith('osx') else stage/'publish'
    target.mkdir(parents=True)
    subprocess.run(['dotnet','publish',str(root/'src/LubcubsLauncher.Desktop'),'-c','Release','-r',rid,
        '--self-contained','true',f'-p:Version={version}','-p:PublishSingleFile=true',
        '-p:IncludeNativeLibrariesForSelfExtract=true','-p:IncludeAllContentForSelfExtract=true',
        '-p:EnableCompressionInSingleFile=true','-p:PublishTrimmed=true','-p:TrimMode=partial','-p:DebugType=None','-p:DebugSymbols=false',
        '-p:CopyOutputSymbolsToPublishDirectory=false','-o',str(target),'-v','quiet'],check=True,cwd=root)
    binary=target/('LubcubsLauncher.exe' if rid=='win-x64' else 'LubcubsLauncher')
    # Native NuGet packages can copy optional PDBs despite managed-symbol publish flags.
    for symbols in target.glob('*.pdb'): symbols.unlink()
    leftovers=[p.name for p in target.iterdir() if p!=binary]
    if not binary.is_file() or leftovers:
        raise RuntimeError(f'Expected a single binary, found sidecar files: {leftovers}')
    binary.chmod(0o755)
    releases=root/'releases';releases.mkdir(exist_ok=True)
    stem=f'LubcubsLauncher-v{version}-{rid}'
    if rid.startswith('osx'):
        app=stage/'Lubcubs Launcher.app'
        numeric=version.split('-')[0]
        (app/'Contents'/'Info.plist').write_bytes(plistlib.dumps(dict(
            CFBundleName='Lubcubs Launcher', CFBundleDisplayName='Lubcubs Launcher',
            CFBundleIdentifier='com.lubcubs.personal.launcher', CFBundleVersion=numeric,
            CFBundleShortVersionString=version, CFBundleExecutable='LubcubsLauncher',
            CFBundlePackageType='APPL', NSHighResolutionCapable=True, LSMinimumSystemVersion='12.0')))
        if platform.system()=='Darwin':
            subprocess.run(['codesign','--force','--deep','--sign','-',str(app)],check=True)
            subprocess.run(['codesign','--verify','--deep','--strict',str(app)],check=True)
        out=releases/(stem+'.app.zip')
        if platform.system()=='Darwin':
            subprocess.run(['ditto','-c','-k','--sequesterRsrc','--keepParent',str(app),str(out)],check=True)
        else:
            with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as z:
                for p in app.rglob('*'):
                    if p.is_file(): z.write(p,p.relative_to(stage))
    else:
        out=releases/(stem+('.exe' if rid=='win-x64' else ''))
        shutil.copy2(binary,out)
    with out.open('rb') as binary:
        checksum=hashlib.file_digest(binary,'sha256').hexdigest()
    (releases/(out.name+'.sha256')).write_text(checksum+'  '+out.name+'\n')
    print('PACKAGED',out,flush=True)
    return out

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--rid',choices=RIDS);parser.add_argument('--version');args=parser.parse_args()
    saved=validate_version((root/'VERSION').read_text().strip())
    version=validate_version(args.version or saved)
    if version!=saved: raise ValueError(f'Requested version {version} does not match VERSION ({saved})')
    for rid in ([args.rid] if args.rid else RIDS): package(rid,version)
if __name__=='__main__':main()
