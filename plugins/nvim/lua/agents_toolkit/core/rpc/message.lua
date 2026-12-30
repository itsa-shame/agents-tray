-- JSON-RPC 2.0 messages: what a line read from the channel is, and the messages this side writes.
local errors = require('agents_toolkit.core.rpc.errors')
local json = require('agents_toolkit.core.json')

local M = {}

--- The `id` of a message: a number or a string, json.null for null, nil when missing or of another type.
local function id_of(fields)
  local id = fields.id
  if id == json.null then
    return json.null
  end
  if type(id) == 'number' or type(id) == 'string' then
    return id
  end
  return nil
end

local function error_body(value)
  if not json.is_object(value) then
    return { code = errors.codes.internal_error, message = tostring(value) }
  end
  return {
    code = type(value.code) == 'number' and value.code or errors.codes.internal_error,
    message = type(value.message) == 'string' and value.message or 'An error without a message.',
    data = value.data ~= json.null and value.data or nil,
  }
end

local function invalid(id, code, message)
  return { kind = 'invalid', id = id or json.null, code = code, message = message }
end

--- Sorts one line out: { kind = 'request'|'notification'|'result'|'error'|'invalid', ... }.
function M.classify(line)
  local value = json.decode(line)
  if value == nil then
    return invalid(nil, errors.codes.parse_error, 'The line is not JSON.')
  end
  if not json.is_object(value) then
    return invalid(nil, errors.codes.invalid_request, 'The message is not an object.')
  end

  local id = id_of(value)
  if type(value.method) == 'string' then
    if value.id == nil then
      return { kind = 'notification', method = value.method, params = value.params }
    end
    if id ~= nil and id ~= json.null then
      return { kind = 'request', id = id, method = value.method, params = value.params }
    end
    return invalid(nil, errors.codes.invalid_request, 'The request has no usable id.')
  end
  if id ~= nil and value.error ~= nil then
    return { kind = 'error', id = id, error = error_body(value.error) }
  end
  if id ~= nil and value.result ~= nil then
    return { kind = 'result', id = id, result = value.result ~= json.null and value.result or nil }
  end
  return invalid(id, errors.codes.invalid_request, 'The message is not a request.')
end

function M.request(id, method, params)
  return { jsonrpc = '2.0', id = id, method = method, params = params }
end

function M.notification(method, params)
  return { jsonrpc = '2.0', method = method, params = params }
end

function M.result(id, result)
  return { jsonrpc = '2.0', id = id, result = result == nil and json.null or result }
end

function M.error(id, body)
  local err = { code = body.code, message = body.message, data = body.data }
  return { jsonrpc = '2.0', id = id == nil and json.null or id, error = err }
end

return M
