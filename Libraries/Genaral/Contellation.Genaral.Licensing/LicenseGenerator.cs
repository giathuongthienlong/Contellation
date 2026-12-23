// Thêm mới: Sinh nội dung LICENSE chuẩn (MIT, Apache-2.0, BSD, GPL/LGPL/MPL, Unlicense, Proprietary)
// và ghi tệp UTF-8 không BOM; kiểm tra đầu vào bằng Contellation.Genaral.Validations.
using System.Text;
using Contellation.Genaral.Validations;

namespace Contellation.Genaral.Licensing
{
    /// <summary>
    /// Bộ sinh giấy phép phần mềm cho dự án Contellation (thuần .NET BCL).
    /// </summary>
    public static class LicenseGenerator
    {
        private static readonly Dictionary<LicenseType, LicenseMetadata> _metadata = new()
        {
            [LicenseType.Mit] = new(LicenseType.Mit, "MIT", "MIT License", "Cho phép sử dụng, chỉnh sửa, phân phối thương mại; chỉ cần giữ thông báo bản quyền.", true, false),
            [LicenseType.Apache2] = new(LicenseType.Apache2, "Apache-2.0", "Apache License 2.0", "Cho phép dùng thương mại, có điều khoản cấp quyền sáng chế và yêu cầu ghi nhận thay đổi.", true, false),
            [LicenseType.Bsd2Clause] = new(LicenseType.Bsd2Clause, "BSD-2-Clause", "BSD 2-Clause License", "Cho phép dùng thương mại với điều kiện giữ thông báo bản quyền và điều khoản miễn trừ.", true, false),
            [LicenseType.Bsd3Clause] = new(LicenseType.Bsd3Clause, "BSD-3-Clause", "BSD 3-Clause License", "Giống BSD-2 nhưng thêm điều khoản cấm dùng tên tác giả để quảng cáo.", true, false),
            [LicenseType.Gpl3] = new(LicenseType.Gpl3, "GPL-3.0-only", "GNU General Public License v3.0", "Copyleft mạnh: phân phối bản chỉnh sửa phải công khai mã nguồn dưới GPL.", true, true),
            [LicenseType.Lgpl3] = new(LicenseType.Lgpl3, "LGPL-3.0-only", "GNU Lesser General Public License v3.0", "Copyleft yếu cho thư viện: ứng dụng liên kết động không bắt buộc GPL.", true, true),
            [LicenseType.Mpl2] = new(LicenseType.Mpl2, "MPL-2.0", "Mozilla Public License 2.0", "Copyleft theo từng tệp: chỉ các tệp chỉnh sửa phải công khai mã nguồn dưới MPL.", true, true),
            [LicenseType.Unlicense] = new(LicenseType.Unlicense, "Unlicense", "The Unlicense", "Phát hành vào phạm vi công cộng, gần như không ràng buộc bản quyền.", true, false),
            [LicenseType.Proprietary] = new(LicenseType.Proprietary, "LicenseRef-Proprietary", "Proprietary License", "Bảo lưu mọi quyền; cấm sao chép/phân phối khi chưa có thỏa thuận riêng.", false, false)
        };

        /// <summary>Lấy siêu dữ liệu (SPDX, tóm tắt tiếng Việt, quyền sử dụng) của một loại giấy phép.</summary>
        public static LicenseMetadata GetMetadata(LicenseType licenseType) =>
            _metadata.TryGetValue(licenseType, out LicenseMetadata? meta)
                ? meta
                : throw new ArgumentOutOfRangeException(nameof(licenseType), licenseType, "Loại giấy phép không được hỗ trợ.");

        /// <summary>
        /// Sinh toàn bộ nội dung tệp <c>LICENSE</c> theo <paramref name="options"/>.
        /// </summary>
        public static string Generate(LicenseOptions options)
        {
            ValidateOptions(options);
            string year = options.FormatYearRange();
            string author = options.AuthorName.Trim();
            string project = string.IsNullOrWhiteSpace(options.ProjectName) ? "this software" : options.ProjectName.Trim();

            return options.LicenseType switch
            {
                LicenseType.Mit => BuildMit(year, author),
                LicenseType.Apache2 => BuildApache2(year, author),
                LicenseType.Bsd2Clause => BuildBsd2(year, author),
                LicenseType.Bsd3Clause => BuildBsd3(year, author),
                LicenseType.Gpl3 => BuildGplFamily(year, author, project, "GPL-3.0", "GNU General Public License", "https://www.gnu.org/licenses/gpl-3.0.html", "version 3"),
                LicenseType.Lgpl3 => BuildGplFamily(year, author, project, "LGPL-3.0", "GNU Lesser General Public License", "https://www.gnu.org/licenses/lgpl-3.0.html", "version 3"),
                LicenseType.Mpl2 => BuildMpl2(year, author, project),
                LicenseType.Unlicense => BuildUnlicense(),
                LicenseType.Proprietary => BuildProprietary(year, author, project, options),
                _ => throw new ArgumentOutOfRangeException(nameof(options), options.LicenseType, "Loại giấy phép không được hỗ trợ.")
            };
        }

        /// <summary>
        /// Sinh phần đầu tệp mã nguồn dạng SPDX/copyright ngắn gọn (mặc định tiền tố comment C# <c>//</c>).
        /// </summary>
        public static string GenerateFileHeader(LicenseOptions options, string commentPrefix = "//")
        {
            ValidateOptions(options);
            string prefix = string.IsNullOrWhiteSpace(commentPrefix) ? "//" : commentPrefix.TrimEnd() + " ";
            LicenseMetadata meta = GetMetadata(options.LicenseType);
            var sb = new StringBuilder();

            if (options.IncludeSpdxHeader)
                sb.Append(prefix).Append("SPDX-License-Identifier: ").Append(meta.SpdxId).AppendLine();

            sb.Append(prefix)
                .Append("Copyright (c) ")
                .Append(options.FormatYearRange())
                .Append(' ')
                .Append(options.AuthorName.Trim())
                .AppendLine();

            if (!string.IsNullOrWhiteSpace(options.ProjectName))
                sb.Append(prefix).Append("Project: ").Append(options.ProjectName.Trim()).AppendLine();

            if (!string.IsNullOrWhiteSpace(options.ContactEmail))
                sb.Append(prefix).Append("Contact: ").Append(options.ContactEmail.Trim()).AppendLine();

            return sb.ToString();
        }

        /// <summary>
        /// Ghi tệp <c>LICENSE</c> (UTF-8 không BOM) vào thư mục hoặc đường dẫn tệp chỉ định.
        /// </summary>
        public static string WriteLicenseFile(string directoryOrFilePath, LicenseOptions options, bool overwrite = false)
        {
            if (string.IsNullOrWhiteSpace(directoryOrFilePath))
                throw new ArgumentException("Đường dẫn thư mục hoặc tệp LICENSE không được để trống.", nameof(directoryOrFilePath));

            string text = Generate(options);
            string path = ResolveLicensePath(directoryOrFilePath);

            if (File.Exists(path) && !overwrite)
                throw new IOException($"Tệp '{path}' đã tồn tại. Hãy đặt overwrite = true nếu muốn ghi đè.");

            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            // Ghi UTF-8 không BOM để tương thích công cụ SPDX và GitHub LICENSE detector.
            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            return path;
        }

        /// <summary>Bản bất đồng bộ của <see cref="WriteLicenseFile"/>.</summary>
        public static async Task<string> WriteLicenseFileAsync(
            string directoryOrFilePath,
            LicenseOptions options,
            bool overwrite = false,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directoryOrFilePath))
                throw new ArgumentException("Đường dẫn thư mục hoặc tệp LICENSE không được để trống.", nameof(directoryOrFilePath));

            string text = Generate(options);
            string path = ResolveLicensePath(directoryOrFilePath);

            if (File.Exists(path) && !overwrite)
                throw new IOException($"Tệp '{path}' đã tồn tại. Hãy đặt overwrite = true nếu muốn ghi đè.");

            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            await File.WriteAllTextAsync(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken).ConfigureAwait(false);
            return path;
        }

        private static void ValidateOptions(LicenseOptions options)
        {
            if (options is null)
                throw new ArgumentNullException(nameof(options));

            // Kiểm tra bằng chính thư viện Validations vừa thêm để đảm bảo dữ liệu đầu vào hợp lệ.
            ClassValidator.Validate(options).ThrowIfInvalid();
        }

        private static string ResolveLicensePath(string directoryOrFilePath)
        {
            string full = Path.GetFullPath(directoryOrFilePath);
            if (Directory.Exists(full) || string.IsNullOrEmpty(Path.GetExtension(full)))
                return Path.Combine(full, "LICENSE");
            return full;
        }

        private static string BuildMit(string year, string author) =>
$@"MIT License

Copyright (c) {year} {author}

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the ""Software""), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED ""AS IS"", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
";

        private static string BuildApache2(string year, string author) =>
$@"Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      ""License"" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      ""Licensor"" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      ""Legal Entity"" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      ""control"" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      ""You"" (or ""Your"") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      ""Source"" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      ""Object"" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      ""Work"" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      ""Derivative Works"" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      ""Contribution"" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, ""submitted""
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as ""Not a Contribution.""

      ""Contributor"" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a ""NOTICE"" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an ""AS IS"" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   Copyright {year} {author}

   Licensed under the Apache License, Version 2.0 (the ""License"");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an ""AS IS"" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
";

        private static string BuildBsd2(string year, string author) =>
$@"BSD 2-Clause License

Copyright (c) {year}, {author}
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS ""AS IS""
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
";

        private static string BuildBsd3(string year, string author) =>
$@"BSD 3-Clause License

Copyright (c) {year}, {author}
All rights reserved.

Redistribution and use in source and binary forms, with or without
modification, are permitted provided that the following conditions are met:

1. Redistributions of source code must retain the above copyright notice, this
   list of conditions and the following disclaimer.

2. Redistributions in binary form must reproduce the above copyright notice,
   this list of conditions and the following disclaimer in the documentation
   and/or other materials provided with the distribution.

3. Neither the name of the copyright holder nor the names of its
   contributors may be used to endorse or promote products derived from
   this software without specific prior written permission.

THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS ""AS IS""
AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE LIABLE
FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
";

        private static string BuildGplFamily(
            string year,
            string author,
            string project,
            string shortName,
            string fullName,
            string url,
            string versionLabel) =>
$@"{project}
Copyright (C) {year} {author}

This program is free software: you can redistribute it and/or modify
it under the terms of the {fullName} as published by
the Free Software Foundation, either {versionLabel} of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
{fullName} for more details.

You should have received a copy of the {fullName}
along with this program.  If not, see <{url}>.

SPDX-License-Identifier: {shortName}
Full license text: {url}
";

        private static string BuildMpl2(string year, string author, string project) =>
$@"{project}
Copyright (c) {year} {author}

This Source Code Form is subject to the terms of the Mozilla Public
License, v. 2.0. If a copy of the MPL was not distributed with this
file, You can obtain one at https://mozilla.org/MPL/2.0/.

SPDX-License-Identifier: MPL-2.0
";

        private static string BuildUnlicense() =>
@"This is free and unencumbered software released into the public domain.

Anyone is free to copy, modify, publish, use, compile, sell, or
distribute this software, either in source code form or as a compiled
binary, for any purpose, commercial or non-commercial, and by any
means.

In jurisdictions that recognize copyright laws, the author or authors
of this software dedicate any and all copyright interest in the
software to the public domain. We make this dedication for the benefit
of the public at large and to the detriment of our heirs and
successors. We intend this dedication to be an overt act of
relinquishment in perpetuity of all present and future rights to this
software under copyright law.

THE SOFTWARE IS PROVIDED ""AS IS"", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.
IN NO EVENT SHALL THE AUTHORS BE LIABLE FOR ANY CLAIM, DAMAGES OR
OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE,
ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR
OTHER DEALINGS IN THE SOFTWARE.

For more information, please refer to <https://unlicense.org>
";

        private static string BuildProprietary(string year, string author, string project, LicenseOptions options)
        {
            var sb = new StringBuilder();
            sb.AppendLine("PROPRIETARY SOFTWARE LICENSE");
            sb.AppendLine();
            sb.Append("Copyright (c) ").Append(year).Append(' ').Append(author).AppendLine(".");
            sb.Append("All rights reserved.");
            sb.AppendLine();
            sb.AppendLine();
            sb.Append("Project: ").Append(project).AppendLine();
            if (!string.IsNullOrWhiteSpace(options.ContactEmail))
                sb.Append("Contact: ").Append(options.ContactEmail!.Trim()).AppendLine();
            sb.AppendLine();
            sb.AppendLine("This software and associated documentation files (the \"Software\") are the");
            sb.AppendLine("confidential and proprietary information of the copyright holder.");
            sb.AppendLine("Unauthorized copying, modification, distribution, or use of this Software,");
            sb.AppendLine("via any medium, is strictly prohibited without the prior written consent");
            sb.AppendLine("of the copyright holder.");
            sb.AppendLine();
            sb.AppendLine("THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND.");
            if (!string.IsNullOrWhiteSpace(options.CustomTerms))
            {
                sb.AppendLine();
                sb.AppendLine("Additional terms:");
                sb.AppendLine(options.CustomTerms.Trim());
            }
            return sb.ToString();
        }
    }
}
