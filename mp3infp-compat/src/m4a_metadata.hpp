#pragma once

#include <cstddef>
#include <string>
#include <unordered_map>

namespace m4a {
using Tags = std::unordered_map<std::string, std::string>;

// Parses common iTunes-style metadata from an ISO BMFF/MP4 byte buffer.
// Returns false for malformed/truncated input. Unknown boxes are skipped.
bool parse_metadata(const unsigned char* bytes, std::size_t size, Tags& out);
}
