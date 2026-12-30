-- Errors of the channel: error answers (sent or received), a closed connection, a request not answered in time.
local M = {}

--- JSON-RPC error codes of the backend's channel (docs/protocol/README.md, "Errors").
M.codes = {
  refused = -32000,
  parse_error = -32700,
  invalid_request = -32600,
  method_not_found = -32601,
  invalid_params = -32602,
  internal_error = -32603,
}

--- `data.kind` of a refused call that names something the other end does not know (e.g. a protocol version).
M.INVALID_ARGUMENT_KIND = 'invalidArgument'

local RpcError = {}
RpcError.__index = RpcError
RpcError.__tostring = function(self)
  return self.message
end

local function make(fields)
  return setmetatable(fields, RpcError)
end

--- An error answer: raise it with error(...) in a request handler to answer with it; received ones come the same way.
function M.rpc(code, message, data)
  return make({ type = 'rpc', code = code, message = message, data = data })
end

--- The connection ended before the answer came.
function M.closed(message)
  return make({ type = 'closed', message = message or 'The connection closed.' })
end

--- The answer did not come in time.
function M.timeout(method, ms)
  return make({ type = 'timeout', message = string.format('%s was not answered within %d ms.', method, ms) })
end

--- Whether a value is one of these errors (of `type` when given).
function M.is(value, type_name)
  return getmetatable(value) == RpcError and (type_name == nil or value.type == type_name)
end

--- `data.kind` of an error answer, when it has one.
function M.kind(err)
  if not M.is(err, 'rpc') or type(err.data) ~= 'table' then
    return nil
  end
  return type(err.data.kind) == 'string' and err.data.kind or nil
end

--- Any caught value as one line of text.
function M.describe(value)
  if M.is(value) then
    return value.message
  end
  return tostring(value)
end

return M
