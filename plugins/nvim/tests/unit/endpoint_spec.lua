local t = require('harness')
local data_folder = require('traika.core.data_folder')
local endpoint = require('traika.core.endpoint')

local INSTANCE = 'C:\\Users\\user\\AppData\\Local\\Traika\\backend'
local VECTOR = 'Traika-fc823f837b4b4801'

t.describe('endpoint', function()
  t.it('names the pipe as the backend does (the contract\'s test vector)', function()
    t.eq(endpoint.pipe_name(INSTANCE), VECTOR)
    t.eq(endpoint.for_folder(INSTANCE, 'windows'), '\\\\.\\pipe\\' .. VECTOR)
  end)

  t.it('gives every spelling of the folder one pipe: case, trailing separators, forward slashes, . and ..', function()
    for _, spelling in ipairs({
      'c:\\users\\USER\\appdata\\local\\traika\\backend',
      INSTANCE .. '\\',
      INSTANCE .. '\\\\',
      'C:/Users/user/AppData/Local/Traika/backend/',
      'C:\\Users\\user\\AppData\\Local\\Traika\\x\\..\\backend',
      'C:\\Users\\user\\.\\AppData\\Local\\\\Traika\\backend',
    }) do
      t.eq(endpoint.pipe_name(spelling), VECTOR, spelling)
    end
  end)

  t.it('resolves a relative folder from the working folder', function()
    t.eq(endpoint.pipe_name('Traika\\backend', 'C:\\Users\\user\\AppData\\Local'), VECTOR)
    t.eq(endpoint.pipe_name('..\\Traika\\backend', 'C:\\Users\\user\\AppData\\Local\\Temp'), VECTOR)
  end)

  t.it('matches pipe names .NET computed for non-ASCII and UNC paths', function()
    -- NamedPipeTransport.NameFor's rule run on .NET 10 (ICU) for these folders.
    local vectors = {
      ['C:\\Users\\stra\195\159e\\AppData\\Local\\Traika\\backend'] = 'Traika-f101903198c04b14',
      ['C:\\Users\\J\195\188rgen \195\150lmann\\AppData\\Local\\Traika\\backend'] = 'Traika-8df958c51fa9abff',
      ['C:\\Users\\\199\134emal \196\177\197\161\196\177k\\AppData\\Local\\Traika\\backend'] =
        'Traika-5ae6ef0ae5ab083f',
      ['C:\\Users\\\208\148\208\188\208\184\209\130\209\128\208\184\208\185\\AppData\\Local\\Traika\\backend'] =
        'Traika-51a2a5ac1595980b',
      ['D:\\TrayData\\backend'] = 'Traika-e13dbe510c4187b1',
      ['\\\\server\\share\\Traika\\backend'] = 'Traika-077fdb569a1b0065',
    }
    for folder, name in pairs(vectors) do
      t.eq(endpoint.pipe_name(folder), name, folder)
    end
  end)

  t.it('upper-cases like .NET\'s ToUpperInvariant: one character to one, ß and ı kept', function()
    t.eq(endpoint.upper_invariant('abc xyz 09_-'), 'ABC XYZ 09_-')
    t.eq(endpoint.upper_invariant('stra\195\159e'), 'STRA\195\159E') -- ß stays (Neovim alone gives ẞ)
    t.eq(endpoint.upper_invariant('\196\177'), '\196\177') -- the dotless ı stays (Neovim alone gives I)
    t.eq(endpoint.upper_invariant('\195\169'), '\195\137') -- é -> É
    t.eq(endpoint.upper_invariant('\199\134'), '\199\132') -- ǆ -> Ǆ (one character, not two)
    t.eq(endpoint.upper_invariant('\208\180'), '\208\148') -- д -> Д
    t.eq(endpoint.upper_invariant('\255a'), '\255A') -- a byte that is not UTF-8 stays
    t.neq(endpoint.pipe_name('C:\\Users\\stra\195\159e\\x'), endpoint.pipe_name('C:\\Users\\strasse\\x'))
  end)

  t.it('uses <data>/backend/backend.sock on macOS and Linux', function()
    t.eq(endpoint.for_folder('/home/user/.local/share/Traika/backend', 'linux'),
      '/home/user/.local/share/Traika/backend/backend.sock')
    t.eq(endpoint.for_folder('/Users/user/Library/Application Support/Traika/backend', 'macos'),
      '/Users/user/Library/Application Support/Traika/backend/backend.sock')
  end)

  t.it('follows TRAIKA_DATA to the endpoint', function()
    local function source(env, os, home)
      return { getenv = function(name) return env[name] end, os = os, home = home }
    end
    local windows = data_folder.data_folder(source({ TRAIKA_DATA = 'D:\\TrayData' }, 'windows', 'C:\\Users\\user'))
    t.eq(data_folder.backend_folder(windows, 'windows'), 'D:\\TrayData\\backend')
    t.eq(endpoint.for_folder(data_folder.backend_folder(windows, 'windows'), 'windows'),
      '\\\\.\\pipe\\Traika-e13dbe510c4187b1')
    local linux = data_folder.data_folder(source({ TRAIKA_DATA = '/tmp/tray/' }, 'linux', '/home/user'))
    t.eq(endpoint.for_folder(data_folder.backend_folder(linux, 'linux'), 'linux'), '/tmp/tray/backend/backend.sock')
  end)

  t.it('finds the default Windows data folder\'s pipe: the test vector again', function()
    local data = data_folder.data_folder({
      getenv = function(name)
        return ({ LOCALAPPDATA = 'C:\\Users\\user\\AppData\\Local' })[name]
      end,
      os = 'windows',
      home = 'C:\\Users\\user',
    })
    t.eq(endpoint.for_folder(data_folder.backend_folder(data, 'windows'), 'windows'), '\\\\.\\pipe\\' .. VECTOR)
  end)
end)
