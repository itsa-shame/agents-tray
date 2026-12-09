import * as assert from 'assert/strict';
import { ownsFolder, samePath } from '../../src/core/paths';

describe('samePath', () => {
  it('ignores case on Windows', () => {
    assert.ok(samePath('C:\\Users\\user\\Projects\\Site', 'c:\\users\\USER\\projects\\site', 'win32'));
  });

  it('ignores trailing separators', () => {
    assert.ok(samePath('C:\\Users\\user\\site\\', 'C:\\Users\\user\\site', 'win32'));
    assert.ok(samePath('C:\\Users\\user\\site\\\\', 'C:\\Users\\user\\site/', 'win32'));
    assert.ok(samePath('/home/user/site/', '/home/user/site', 'linux'));
  });

  it('treats forward and back slashes alike on Windows', () => {
    assert.ok(samePath('C:/Users/user/site', 'C:\\Users\\user\\site', 'win32'));
    assert.ok(samePath('C:\\Users/user\\site/', 'c:/users/user/site', 'win32'));
  });

  it('resolves . and .. segments', () => {
    assert.ok(samePath('C:\\Users\\user\\x\\..\\site', 'C:\\Users\\user\\site', 'win32'));
    assert.ok(samePath('/home/user/./site', '/home/user/site', 'linux'));
  });

  it('keeps case on Linux and ignores it on macOS', () => {
    assert.equal(samePath('/home/user/Site', '/home/user/site', 'linux'), false);
    assert.ok(samePath('/Users/user/Site', '/users/user/site', 'darwin'));
  });

  it('tells different folders apart', () => {
    assert.equal(samePath('C:\\Users\\user\\site', 'C:\\Users\\user\\site2', 'win32'), false);
    assert.equal(samePath('C:\\Users\\user\\site', 'D:\\Users\\user\\site', 'win32'), false);
  });
});

describe('ownsFolder', () => {
  const folders = ['c:\\Users\\user\\Projects\\site', 'c:\\Users\\user\\Projects\\api'];

  it('finds the folder among the window\'s workspace folders', () => {
    assert.ok(ownsFolder(folders, 'C:\\Users\\user\\Projects\\api\\', 'win32'));
    assert.ok(ownsFolder(folders, 'C:/Users/user/Projects/site', 'win32'));
  });

  it('does not take a subfolder, a parent or another folder', () => {
    assert.equal(ownsFolder(folders, 'C:\\Users\\user\\Projects\\site\\src', 'win32'), false);
    assert.equal(ownsFolder(folders, 'C:\\Users\\user\\Projects', 'win32'), false);
    assert.equal(ownsFolder(folders, 'C:\\Users\\user\\Projects\\web', 'win32'), false);
  });

  it('owns nothing without workspace folders', () => {
    assert.equal(ownsFolder([], 'C:\\Users\\user\\Projects\\site', 'win32'), false);
  });
});
