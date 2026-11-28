import importlib.util, pathlib, plistlib, tempfile, unittest, zipfile
from unittest.mock import patch
spec=importlib.util.spec_from_file_location('launcher_package', pathlib.Path(__file__).with_name('package.py'))
package=importlib.util.module_from_spec(spec);spec.loader.exec_module(package)

class PackagingTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.old=package.root;package.root=pathlib.Path(self.temp.name)
    def tearDown(self):
        package.root=self.old;self.temp.cleanup()
    def publish(self,args,**kwargs):
        self.assertIn('-p:PublishSingleFile=true',args)
        self.assertIn('-p:IncludeNativeLibrariesForSelfExtract=true',args)
        target=pathlib.Path(args[args.index('-o')+1]);rid=args[args.index('-r')+1]
        (target/('LubcubsLauncher.exe' if rid=='win-x64' else 'LubcubsLauncher')).write_bytes(b'test-binary')
    def test_windows_is_one_exe(self):
        with patch.object(package.subprocess,'run',side_effect=self.publish):out=package.package('win-x64','0.1.0')
        self.assertEqual(out.name,'LubcubsLauncher-v0.1.0-win-x64.exe')
        self.assertEqual(out.read_bytes(),b'test-binary')
        self.assertTrue(out.with_name(out.name+'.sha256').is_file())
    def test_linux_is_one_executable(self):
        with patch.object(package.subprocess,'run',side_effect=self.publish):out=package.package('linux-x64','0.1.0')
        self.assertEqual(out.name,'LubcubsLauncher-v0.1.0-linux-x64')
    def test_mac_contains_one_app_and_matching_version(self):
        with patch.object(package.subprocess,'run',side_effect=self.publish),patch.object(package.platform,'system',return_value='Linux'):out=package.package('osx-arm64','0.2.1-beta.1')
        with zipfile.ZipFile(out) as z:
            self.assertEqual({n.split('/')[0] for n in z.namelist()},{'Lubcubs Launcher.app'})
            info=plistlib.loads(z.read('Lubcubs Launcher.app/Contents/Info.plist'))
            self.assertEqual(info['CFBundleShortVersionString'],'0.2.1-beta.1')
            self.assertEqual(info['CFBundleVersion'],'0.2.1')
    def test_sidecars_fail_the_build(self):
        def bad(args,**kwargs):
            self.publish(args,**kwargs);target=pathlib.Path(args[args.index('-o')+1]);(target/'sidecar.dll').write_bytes(b'unexpected')
        with patch.object(package.subprocess,'run',side_effect=bad),self.assertRaisesRegex(RuntimeError,'sidecar'):package.package('win-x64','0.1.0')
    def test_optional_native_symbols_are_not_shipped(self):
        def symbols(args,**kwargs):
            self.publish(args,**kwargs);target=pathlib.Path(args[args.index('-o')+1]);(target/'libSkiaSharp.pdb').write_bytes(b'debug symbols')
        with patch.object(package.subprocess,'run',side_effect=symbols):out=package.package('win-x64','0.1.1')
        self.assertEqual(out.read_bytes(),b'test-binary')
        self.assertFalse((package.root/'build/win-x64/publish/libSkiaSharp.pdb').exists())
    def test_invalid_versions_are_rejected(self):
        for value in ['v0.1.0','latest','0.1','../test','0.1.0;echo unsafe']:
            with self.assertRaises(ValueError):package.validate_version(value)

if __name__=='__main__':unittest.main()
