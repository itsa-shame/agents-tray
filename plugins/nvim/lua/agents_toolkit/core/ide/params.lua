-- The parameters of the backend's requests, checked.
local constants = require('agents_toolkit.core.constants')
local errors = require('agents_toolkit.core.rpc.errors')
local json = require('agents_toolkit.core.json')

local M = {}

--- Whether a value is a launch id: 32 lower-case hex digits.
function M.is_launch_id(value)
  return type(value) == 'string' and #value == constants.LAUNCH_ID_LENGTH and value:match('^[0-9a-f]+$') ~= nil
end

--- Reads `ide.open`'s parameters: a launch id, a folder, a command (a list of strings) and an optional title.
--- Returns { launch, folder, title, command }, or nil and why they are refused.
function M.parse_open(params)
  if not json.is_object(params) then
    return nil, 'the parameters are not an object'
  end
  if not M.is_launch_id(params.launch) then
    return nil, 'launch is not an id of 32 lower-case hex digits'
  end
  local folder = json.non_empty_string(params, 'folder')
  if folder == nil then
    return nil, 'there is no folder'
  end
  local command = json.string_list(params, 'command')
  if command == nil then
    return nil, 'there is no command (a list of strings)'
  end
  if not json.is_absent(params, 'title') and type(params.title) ~= 'string' then
    return nil, 'title is not a string'
  end
  local title = json.non_empty_string(params, 'title') or constants.DEFAULT_TITLE
  return { launch = params.launch, folder = folder, title = title, command = vim.list_slice(command, 1) }
end

--- `ide.focus`'s and `ide.close`'s `launch`; a missing one raises an error answer (-32602).
function M.launch_of(params)
  local launch = json.is_object(params) and params.launch or nil
  if type(launch) ~= 'string' then
    error(errors.rpc(errors.codes.invalid_params, 'launch is missing or not a string.'), 0)
  end
  return launch
end

return M
