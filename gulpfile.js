"use strict";

const { rm } = require("node:fs/promises");
const gulp = require("gulp");
const concat = require("gulp-concat");
const cleanCSS = require("gulp-clean-css");
const uglify = require("gulp-uglify");

const webroot = "./Tailspin.SpaceGame.Web/wwwroot/";

const paths = {
  js: webroot + "js/**/*.js",
  minJs: webroot + "js/**/*.min.js",
  css: webroot + "css/**/*.css",
  minCss: webroot + "css/**/*.min.css",
  concatJsDest: webroot + "js/site.min.js",
  concatCssDest: webroot + "css/site.min.css"
};

gulp.task("clean:js", () => rm(paths.concatJsDest, { force: true }));
gulp.task("clean:css", () => rm(paths.concatCssDest, { force: true }));
gulp.task("clean", gulp.series("clean:js", "clean:css"));

gulp.task("min:js", () =>
  gulp.src([paths.js, "!" + paths.minJs], { base: "." })
    .pipe(concat(paths.concatJsDest))
    .pipe(uglify())
    .pipe(gulp.dest(".")));

gulp.task("min:css", () =>
  gulp.src([paths.css, "!" + paths.minCss])
    .pipe(concat(paths.concatCssDest))
    .pipe(cleanCSS())
    .pipe(gulp.dest(".")));

gulp.task("min", gulp.series("min:js", "min:css"));

// Tarea que se ejecuta al llamar a gulp sin argumentos.
gulp.task("default", gulp.series("min"));
