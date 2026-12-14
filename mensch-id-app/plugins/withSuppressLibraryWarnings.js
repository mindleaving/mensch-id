const { withProjectBuildGradle, withGradleProperties } = require('expo/config-plugins');

const marker = '// @suppress-library-warnings';
const block = `
${marker}
subprojects { p ->
  if (p.name == 'app') return
  p.tasks.withType(JavaCompile).configureEach {
    options.compilerArgs += ['-Xlint:none', '-nowarn', '-XDsuppressNotes']
  }
  p.tasks.matching { it.class.name.contains('KotlinCompile') }.configureEach {
    compilerOptions.suppressWarnings.set(true)
  }
}
`;

module.exports = (config) => {
    config = withProjectBuildGradle(config, (c) => {
        if (!c.modResults.contents.includes(marker)) {
            c.modResults.contents += block;
        }
        return c;
    });
    return withGradleProperties(config, (c) => {
        c.modResults = c.modResults.filter((i) => i.key !== 'org.gradle.warning.mode');
        c.modResults.push({ type: 'property', key: 'org.gradle.warning.mode', value: 'none' });
        return c;
    });
};
